using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Login;

internal sealed class LoginCommandHandler(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result.Failure<LoginResponse>(DomainErrors.User.InvalidCredentials);

        if (!user.IsActive)
            return Result.Failure<LoginResponse>(DomainErrors.User.AccountDeactivated);

        var isPasswordValid = await userManager.CheckPasswordAsync(user, request.Password);
        if (!isPasswordValid)
            return Result.Failure<LoginResponse>(DomainErrors.User.InvalidCredentials);

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles);
        var rawRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        var refreshTokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken)));

        var expiryUtc = dateTimeProvider.UtcNow.AddDays(7);
        user.SetRefreshToken(refreshTokenHash, expiryUtc);
        user.RecordLogin();

        await userManager.UpdateAsync(user);

        return Result.Success(new LoginResponse(
            accessToken,
            rawRefreshToken,
            dateTimeProvider.UtcNow.AddMinutes(15)));
    }
}
