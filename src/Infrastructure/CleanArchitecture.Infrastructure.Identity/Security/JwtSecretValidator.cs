using System.Text;

namespace CleanArchitecture.Infrastructure.Identity.Security;

/// <summary>
/// Memvalidasi kekuatan dan keamanan konfigurasi <c>Jwt:Secret</c> pada saat startup.
/// Mencegah aplikasi berjalan di Production dengan secret kosong, terlalu pendek, atau placeholder bawaan template.
/// </summary>
public static class JwtSecretValidator
{
    public const int MinimumSecretBytes = 32;

    public const string DevelopmentPlaceholder =
        "YourSuperSecretKeyForJWTTokenGenerationChangeThisInProduction!@#$%";

    public static void Validate(string? secret, string? environmentName)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT secret ('Jwt:Secret') is not configured. Provide a cryptographically strong secret (at least 32 bytes) via environment variable 'Jwt__Secret' or a secret manager.");
        }

        var byteCount = Encoding.UTF8.GetByteCount(secret);
        if (byteCount < MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                $"JWT secret ('Jwt:Secret') is too short ({byteCount} bytes). HMAC-SHA256 requires at least {MinimumSecretBytes} bytes (256 bits).");
        }

        var isDevelopment = string.Equals(environmentName, "Development", StringComparison.OrdinalIgnoreCase);
        if (!isDevelopment && IsPlaceholderSecret(secret))
        {
            throw new InvalidOperationException(
                $"Insecure default JWT secret placeholder is not allowed in '{environmentName ?? "Production"}' environment. Configure a unique secret via environment variable 'Jwt__Secret'.");
        }
    }

    private static bool IsPlaceholderSecret(string secret) =>
        string.Equals(secret, DevelopmentPlaceholder, StringComparison.Ordinal) ||
        secret.Contains("ChangeThisInProduction", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(secret.Trim(), "CHANGE_ME", StringComparison.OrdinalIgnoreCase);
}
