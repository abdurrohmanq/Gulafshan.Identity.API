using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshan.Identity.Infrastructure.Authentication;

public interface IRsaKeyProvider
{
    string KeyId { get; }

    RsaSecurityKey GetSigningKey();
    RsaSecurityKey GetValidationKey();

    // Public parameters only — safe to expose via JWKS
    RSAParameters GetPublicParameters();
}
