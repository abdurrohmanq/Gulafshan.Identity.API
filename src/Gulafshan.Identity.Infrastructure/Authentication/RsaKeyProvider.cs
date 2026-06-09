using System.Security.Cryptography;
using Gulafshan.Identity.Infrastructure.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshan.Identity.Infrastructure.Authentication;

// Singleton — RSA key is loaded once on startup and shared across all requests.
// Asymmetric signing (RS256) means the private key never leaves this service;
// resource servers only need the public key (available via /.well-known/jwks.json).
// For key rotation: generate a new key, serve both in JWKS, update PrivateKeyPath,
// then remove the old entry from JWKS after existing tokens expire.
internal sealed class RsaKeyProvider : IRsaKeyProvider, IDisposable
{
    private readonly RSA _privateRsa;
    private readonly RSA _publicRsa;
    private readonly RsaSecurityKey _signingKey;
    private readonly RsaSecurityKey _validationKey;
    private bool _disposed;

    public string KeyId { get; }

    public RsaKeyProvider(IOptions<JwtSettings> options, ILogger<RsaKeyProvider> logger)
    {
        _privateRsa = LoadOrGenerateKey(options.Value.PrivateKeyPath, logger);

        var publicParams = _privateRsa.ExportParameters(includePrivateParameters: false);
        KeyId = ComputeKeyId(publicParams.Modulus!);

        _publicRsa = RSA.Create();
        _publicRsa.ImportParameters(publicParams);

        _signingKey = new RsaSecurityKey(_privateRsa) { KeyId = KeyId };
        _validationKey = new RsaSecurityKey(_publicRsa) { KeyId = KeyId };
    }

    public RsaSecurityKey GetSigningKey() => _signingKey;
    public RsaSecurityKey GetValidationKey() => _validationKey;

    public RSAParameters GetPublicParameters() =>
        _publicRsa.ExportParameters(includePrivateParameters: false);

    private static RSA LoadOrGenerateKey(string keyPath, ILogger logger)
    {
        var rsa = RSA.Create(keySizeInBits: 2048);

        if (File.Exists(keyPath))
        {
            rsa.ImportFromPem(File.ReadAllText(keyPath));
            logger.LogInformation("RSA private key loaded from '{Path}'", keyPath);
            return rsa;
        }

        logger.LogWarning(
            "RSA private key not found at '{Path}'. Generating a new key. " +
            "Persist this file — losing it invalidates all issued tokens.",
            keyPath);

        var dir = Path.GetDirectoryName(keyPath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(keyPath, rsa.ExportRSAPrivateKeyPem());
        return rsa;
    }

    // kid = first 8 bytes of SHA-256(modulus) — deterministic per key, stable across restarts
    private static string ComputeKeyId(byte[] modulus)
    {
        var hash = SHA256.HashData(modulus);
        return Convert.ToHexString(hash[..8]).ToLowerInvariant();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _privateRsa.Dispose();
        _publicRsa.Dispose();
        _disposed = true;
    }
}
