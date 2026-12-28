using System.Security.Cryptography;
using System.Text.Json;
using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using Mediator;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Application.Common.Behaviours;

/// <summary>
/// Mediator Pipeline Behaviour untuk mencegah pemrosesan request duplikat (idempotency):
/// - Key cache di-scope berdasarkan <c>{userId|anon}:{RequestType.FullName}:{key}</c>
///   untuk mencegah kebocoran response lintas user maupun tabrakan lintas tipe command.
/// - Memverifikasi SHA-256 fingerprint payload request; penggunaan ulang key yang sama dengan
///   payload berbeda ditolak dengan <see cref="IdempotencyConflictException"/> (HTTP 422).
/// - Mengakuisisi in-flight lock per scoped key sehingga request paralel dengan key sama
///   menunggu eksekusi pertama selesai dan menerima cached response (mencegah race condition).
/// </summary>
public class IdempotencyBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IMessage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IIdempotencyService _idempotencyService;
    private readonly IIdempotencyKeyAccessor _idempotencyKeyAccessor;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<IdempotencyBehaviour<TRequest, TResponse>> _logger;

    public IdempotencyBehaviour(
        IIdempotencyService idempotencyService,
        IIdempotencyKeyAccessor idempotencyKeyAccessor,
        ICurrentUserService currentUserService,
        ILogger<IdempotencyBehaviour<TRequest, TResponse>> logger)
    {
        _idempotencyService = idempotencyService;
        _idempotencyKeyAccessor = idempotencyKeyAccessor;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async ValueTask<TResponse> Handle(
        TRequest request,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        var rawKey = _idempotencyKeyAccessor.GetIdempotencyKey();
        if (string.IsNullOrWhiteSpace(rawKey))
            return await next(request, cancellationToken);

        var normalizedKey = rawKey.Trim();
        var userScope = string.IsNullOrWhiteSpace(_currentUserService.UserId)
            ? "anon"
            : _currentUserService.UserId.Trim();
        var requestTypeScope = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        var scopedKey = $"{userScope}:{requestTypeScope}:{normalizedKey}";
        var requestHash = ComputeRequestHash(request);

        _logger.LogDebug("[Idempotency] Memeriksa key '{ScopedKey}'", scopedKey);

        await using var inFlightLock = await _idempotencyService.AcquireLockAsync(scopedKey, cancellationToken);

        var cached = await _idempotencyService.GetCachedResponseAsync(scopedKey);
        if (cached is not null)
        {
            if (!string.IsNullOrEmpty(cached.RequestHash) &&
                !string.Equals(cached.RequestHash, requestHash, StringComparison.Ordinal))
            {
                throw new IdempotencyConflictException(
                    $"Idempotency-Key '{normalizedKey}' has already been used with a different request payload.");
            }

            _logger.LogInformation(
                "[Idempotency] Key '{Key}' untuk user '{User}' sudah diproses pada {CachedAt:O}. Mengembalikan cached response.",
                normalizedKey, userScope, cached.CachedAt);

            var cachedResponse = JsonSerializer.Deserialize<TResponse>(cached.SerializedResponse, JsonOptions);
            if (cachedResponse is not null)
                return cachedResponse;
        }

        var response = await next(request, cancellationToken);

        try
        {
            var serialized = JsonSerializer.Serialize(response, JsonOptions);
            await _idempotencyService.CacheResponseAsync(
                scopedKey,
                serialized,
                TimeSpan.FromHours(24),
                requestHash);

            _logger.LogDebug("[Idempotency] Response untuk key '{ScopedKey}' berhasil di-cache.", scopedKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Idempotency] Gagal menyimpan cache untuk key '{ScopedKey}'.", scopedKey);
        }

        return response;
    }

    private static string ComputeRequestHash(TRequest request)
    {
        var utf8Json = JsonSerializer.SerializeToUtf8Bytes(request);
        return Convert.ToHexString(SHA256.HashData(utf8Json));
    }
}
