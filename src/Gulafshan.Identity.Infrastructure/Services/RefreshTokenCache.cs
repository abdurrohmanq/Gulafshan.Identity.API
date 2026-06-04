using Gulafshan.Identity.Application.Common.Interfaces;

namespace Gulafshan.Identity.Infrastructure.Services;

// No-op implementation — access tokens expire in 15 min naturally.
// Replace with RedisRefreshTokenCache if instant token revocation becomes a requirement.
internal sealed class RefreshTokenCache : IRefreshTokenCache
{
    public Task BlacklistAccessTokenAsync(string jti, TimeSpan expiry, CancellationToken ct = default)
        => Task.CompletedTask;

    public Task<bool> IsAccessTokenBlacklistedAsync(string jti, CancellationToken ct = default)
        => Task.FromResult(false);
}
