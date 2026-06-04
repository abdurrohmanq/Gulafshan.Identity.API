using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Logout;

internal sealed class LogoutCommandHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUserService currentUserService,
    IRefreshTokenCache refreshTokenCache)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null)
            return Result.Failure(DomainErrors.User.NotFound);

        var user = await userManager.FindByIdAsync(currentUserService.UserId.Value.ToString());
        if (user is null)
            return Result.Failure(DomainErrors.User.NotFound);

        user.RevokeRefreshToken();
        await userManager.UpdateAsync(user);

        await refreshTokenCache.BlacklistAccessTokenAsync(
            request.AccessTokenJti,
            TimeSpan.FromMinutes(15),
            cancellationToken);

        return Result.Success();
    }
}
