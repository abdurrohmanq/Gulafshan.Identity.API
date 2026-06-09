using Gulafshan.Client;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.GoogleAuth;

internal sealed class GoogleAuthCommandHandler(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IDateTimeProvider dateTimeProvider,
    IGulafshanClient gulafshanClient,
    IGoogleTokenValidator googleTokenValidator)
    : IRequestHandler<GoogleAuthCommand, Result<AuthenticateResponse>>
{
    public async Task<Result<AuthenticateResponse>> Handle(
        GoogleAuthCommand request,
        CancellationToken cancellationToken)
    {
        var payload = await googleTokenValidator.ValidateAsync(request.IdToken, cancellationToken);
        if (payload is null)
            return Result.Failure<AuthenticateResponse>(DomainErrors.Google.InvalidToken);

        var user = await userManager.FindByEmailAsync(payload.Email);

        bool isNewUser;

        if (user is null)
        {
            var createResult = await RegisterGoogleUserAsync(payload);
            if (createResult.IsFailure)
                return Result.Failure<AuthenticateResponse>(createResult.Error);

            user = createResult.Value;
            isNewUser = true;
        }
        else
        {
            if (!user.IsActive)
                return Result.Failure<AuthenticateResponse>(DomainErrors.User.AccountDeactivated);

            isNewUser = false;
        }

        return await IssueTokensAsync(user, isNewUser);
    }

    private async Task<Result<ApplicationUser>> RegisterGoogleUserAsync(GoogleTokenPayload payload)
    {
        var user = ApplicationUser.CreateWithGoogle(payload.Email, payload.Name);

        var result = await userManager.CreateAsync(user);
        if (!result.Succeeded)
        {
            var description = result.Errors.First().Description;
            return Result.Failure<ApplicationUser>(Error.Validation("Identity.CreateFailed", description));
        }

        await userManager.AddToRoleAsync(user, "Customer");
        return Result.Success(user);
    }

    private async Task<Result<AuthenticateResponse>> IssueTokensAsync(ApplicationUser user, bool isNewUser)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (customerId, sellerId, storeId) = await FetchIdentityIdsAsync(user.Id, roles);

        var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles, customerId, sellerId, storeId);
        var rawRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        var refreshTokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawRefreshToken)));

        user.SetRefreshToken(refreshTokenHash, dateTimeProvider.UtcNow.AddDays(7));
        user.RecordLogin();

        await userManager.UpdateAsync(user);

        return Result.Success(new AuthenticateResponse(
            accessToken,
            rawRefreshToken,
            dateTimeProvider.UtcNow.AddMinutes(15),
            isNewUser));
    }

    private async Task<(Guid? CustomerId, Guid? SellerId, Guid? StoreId)> FetchIdentityIdsAsync(
        Guid userId,
        IList<string> roles)
    {
        Guid? customerId = null;
        Guid? sellerId = null;
        Guid? storeId = null;

        var tasks = new List<Task>();

        if (roles.Contains("Customer"))
            tasks.Add(FetchCustomerIdAsync());

        if (roles.Contains("Seller"))
            tasks.Add(FetchSellerIdsAsync());

        await Task.WhenAll(tasks);
        return (customerId, sellerId, storeId);

        async Task FetchCustomerIdAsync()
        {
            try { customerId = await gulafshanClient.GetCustomerId(userId); }
            catch { }
        }

        async Task FetchSellerIdsAsync()
        {
            try
            {
                var ids = await gulafshanClient.GetSellerIds(userId);
                sellerId = ids.SellerId;
                storeId = ids.StoreId;
            }
            catch { }
        }
    }
}
