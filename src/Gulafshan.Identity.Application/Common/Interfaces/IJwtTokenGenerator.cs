using Gulafshan.Identity.Domain.Entities;

namespace Gulafshan.Identity.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(ApplicationUser user, IList<string> roles);
    string GenerateRefreshToken();
    Guid? GetUserIdFromExpiredToken(string token);
}
