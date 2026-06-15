using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Gulafshan.Identity.Application.Common;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshan.Identity.Infrastructure.Authentication;

internal sealed class JwtTokenGenerator(
    IOptions<JwtSettings> options,
    IRsaKeyProvider rsaKeyProvider,
    IDateTimeProvider dateTimeProvider) : IJwtTokenGenerator
{
    private readonly JwtSettings _settings = options.Value;

    public string GenerateAccessToken(
        ApplicationUser user,
        IList<string> roles,
        Guid? customerId = null,
        Guid? sellerId = null,
        Guid? storeId = null)
    {
        var claims = BuildClaims(user, roles, customerId, sellerId, storeId);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = dateTimeProvider.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes),
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            // kid header is set automatically from rsaKeyProvider.GetSigningKey().KeyId
            SigningCredentials = new SigningCredentials(
                rsaKeyProvider.GetSigningKey(),
                SecurityAlgorithms.RsaSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(tokenDescriptor));
    }

    public string GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(randomBytes);
    }

    public DateTime GetAccessTokenExpiry() =>
        dateTimeProvider.UtcNow.AddMinutes(_settings.AccessTokenExpiryMinutes);

    public DateTime GetRefreshTokenExpiry() =>
        dateTimeProvider.UtcNow.AddDays(_settings.RefreshTokenExpiryDays);

    public Guid? GetUserIdFromExpiredToken(string token)
    {
        var validationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = rsaKeyProvider.GetValidationKey(),
            ValidateLifetime = false
        };

        // Disable default inbound claim mapping so "sub" stays as "sub" (not remapped to NameIdentifier)
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        try
        {
            var principal = handler.ValidateToken(token, validationParameters, out _);
            var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(userId, out var guid) ? guid : null;
        }
        catch
        {
            return null;
        }
    }

    private static List<Claim> BuildClaims(
        ApplicationUser user,
        IList<string> roles,
        Guid? customerId,
        Guid? sellerId,
        Guid? storeId)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            new("fullName", user.FullName),
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (customerId.HasValue)
            claims.Add(new Claim(GulafashanClaimTypes.CustomerId, customerId.Value.ToString()));

        if (sellerId.HasValue)
            claims.Add(new Claim(GulafashanClaimTypes.SellerId, sellerId.Value.ToString()));

        if (storeId.HasValue)
            claims.Add(new Claim(GulafashanClaimTypes.StoreId, storeId.Value.ToString()));

        return claims;
    }
}
