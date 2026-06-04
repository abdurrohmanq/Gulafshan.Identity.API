namespace Gulafshan.Identity.Application.Common.Interfaces;

public interface IRefreshTokenCache
{
    Task BlacklistAccessTokenAsync(string jti, TimeSpan expiry, CancellationToken ct = default);
    Task<bool> IsAccessTokenBlacklistedAsync(string jti, CancellationToken ct = default);
}
