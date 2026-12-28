namespace CleanArchitecture.Application.Common.Exceptions;

/// <summary>
/// Dilempar ketika <c>Idempotency-Key</c> yang sama dikirim ulang oleh pengguna yang sama
/// untuk tipe command yang sama, tetapi dengan isi payload yang berbeda (HTTP 422 Unprocessable Entity).
/// </summary>
public class IdempotencyConflictException : Exception
{
    public IdempotencyConflictException(string message)
        : base(message)
    {
    }
}
