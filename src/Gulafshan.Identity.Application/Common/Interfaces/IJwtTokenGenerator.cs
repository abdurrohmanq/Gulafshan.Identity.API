using Gulafshan.Identity.Domain.Entities;

namespace Gulafshan.Identity.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(
        ApplicationUser user,
        IList<string> roles,
        Guid? customerId = null,
        Guid? sellerId = null,
        Guid? storeId = null);

    string GenerateRefreshToken();
    Guid? GetUserIdFromExpiredToken(string token);

    /// <summary>Access token amal qilish muddati (UtcNow + sozlamadagi daqiqalar).</summary>
    DateTime GetAccessTokenExpiry();

    /// <summary>Refresh token amal qilish muddati (UtcNow + sozlamadagi kunlar).</summary>
    DateTime GetRefreshTokenExpiry();
}
