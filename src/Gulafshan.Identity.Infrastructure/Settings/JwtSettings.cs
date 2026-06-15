namespace Gulafshan.Identity.Infrastructure.Settings;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public int AccessTokenExpiryMinutes { get; init; } = 1440;
    public int RefreshTokenExpiryDays { get; init; } = 60;

    // Path to PEM-encoded RSA private key.
    // In production override with an absolute path from a secret store or env var.
    public string PrivateKeyPath { get; init; } = "keys/identity-rsa.pem";
}
