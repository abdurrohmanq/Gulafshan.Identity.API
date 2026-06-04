using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.RefreshToken;

internal sealed class RefreshTokenCommandHandler(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var userId = jwtTokenGenerator.GetUserIdFromExpiredToken(request.AccessToken);
        if (userId is null)
            return Result.Failure<RefreshTokenResponse>(DomainErrors.Token.InvalidAccessToken);

        var user = await userManager.FindByIdAsync(userId.Value.ToString());
        if (user is null)
            return Result.Failure<RefreshTokenResponse>(DomainErrors.User.NotFound);

        var incomingHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(request.RefreshToken)));

        if (!user.IsRefreshTokenValid(incomingHash))
            return Result.Failure<RefreshTokenResponse>(DomainErrors.User.InvalidRefreshToken);

        var roles = await userManager.GetRolesAsync(user);
        var newAccessToken = jwtTokenGenerator.GenerateAccessToken(user, roles);
        var newRawRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        var newRefreshTokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(newRawRefreshToken)));

        var expiryUtc = dateTimeProvider.UtcNow.AddDays(7);
        user.SetRefreshToken(newRefreshTokenHash, expiryUtc);

        await userManager.UpdateAsync(user);

        return Result.Success(new RefreshTokenResponse(
            newAccessToken,
            newRawRefreshToken,
            dateTimeProvider.UtcNow.AddMinutes(15)));
    }
}
