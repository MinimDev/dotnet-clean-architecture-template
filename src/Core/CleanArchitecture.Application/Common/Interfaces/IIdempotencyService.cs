namespace CleanArchitecture.Application.Common.Interfaces;

/// <summary>
/// Record yang mewakili response yang telah di-cache untuk request idempoten.
/// </summary>
/// <param name="SerializedResponse">Response body yang sudah di-serialize ke JSON string.</param>
/// <param name="CachedAt">Waktu saat response pertama kali di-cache.</param>
/// <param name="RequestHash">SHA-256 fingerprint payload request asli untuk mendeteksi penyalahgunaan key dengan payload berbeda.</param>
public record IdempotencyResult(string SerializedResponse, DateTime CachedAt, string? RequestHash = null);

/// <summary>
/// Abstraksi untuk mengunci eksekusi in-flight serta menyimpan dan mengambil cached response
/// berdasarkan Idempotency Key yang sudah di-scope per user dan tipe request.
/// </summary>
public interface IIdempotencyService
{
    /// <summary>
    /// Mengakuisisi kunci eksklusif (in-flight lock) untuk <paramref name="scopedKey"/>
    /// agar request duplikat paralel menunggu request pertama selesai dan dilayani dari cache.
    /// </summary>
    Task<IAsyncDisposable> AcquireLockAsync(string scopedKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mengambil cached response berdasarkan scoped idempotency key.
    /// Mengembalikan null jika key belum pernah diproses atau sudah expired.
    /// </summary>
    Task<IdempotencyResult?> GetCachedResponseAsync(string scopedKey);

    /// <summary>
    /// Menyimpan response beserta fingerprint payload ke cache setelah request berhasil diproses.
    /// </summary>
    Task CacheResponseAsync(string scopedKey, string serializedResponse, TimeSpan ttl, string? requestHash = null);
}
