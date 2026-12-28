using CleanArchitecture.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace CleanArchitecture.WebAPI.Services;

/// <summary>
/// Implementasi <see cref="IIdempotencyKeyAccessor"/> untuk WebAPI.
/// Hanya mengembalikan nilai header HTTP <c>Idempotency-Key</c> pada metode mutasi
/// (<c>POST</c>, <c>PUT</c>, <c>PATCH</c>, <c>DELETE</c>) dan mengabaikannya pada <c>GET</c>/<c>HEAD</c>.
/// </summary>
public class HttpIdempotencyKeyAccessor : IIdempotencyKeyAccessor
{
    public const string HeaderName = "Idempotency-Key";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpIdempotencyKeyAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? GetIdempotencyKey()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return null;

        var method = httpContext.Request.Method;
        var isMutatingMethod =
            HttpMethods.IsPost(method) ||
            HttpMethods.IsPut(method) ||
            HttpMethods.IsPatch(method) ||
            HttpMethods.IsDelete(method);

        if (!isMutatingMethod)
            return null;

        if (httpContext.Request.Headers.TryGetValue(HeaderName, out var keyValues))
        {
            var key = keyValues.FirstOrDefault();
            return string.IsNullOrWhiteSpace(key) ? null : key.Trim();
        }

        return null;
    }
}
