using Gulafshan.Client;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;

internal sealed class AuthenticateCommandHandler(
    UserManager<ApplicationUser> userManager,
    IJwtTokenGenerator jwtTokenGenerator,
    IGulafshanClient gulafshanClient)
    : IRequestHandler<AuthenticateCommand, Result<AuthenticateResponse>>
{
    public async Task<Result<AuthenticateResponse>> Handle(
        AuthenticateCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(request.PhoneNumber);

        bool isNewUser;

        if (user is null)
        {
            var createResult = await RegisterPhoneUserAsync(request);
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

    private async Task<Result<ApplicationUser>> RegisterPhoneUserAsync(AuthenticateCommand request)
    {
        var user = ApplicationUser.CreateWithPhone(request.PhoneNumber, request.FullName);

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

        user.SetRefreshToken(refreshTokenHash, jwtTokenGenerator.GetRefreshTokenExpiry());
        user.RecordLogin();

        await userManager.UpdateAsync(user);

        return Result.Success(new AuthenticateResponse(
            accessToken,
            rawRefreshToken,
            jwtTokenGenerator.GetAccessTokenExpiry(),
            isNewUser));
    }

    private async Task<(Guid? CustomerId, Guid? SellerId, Guid? StoreId)> FetchIdentityIdsAsync(
        Guid userId,
        IList<string> roles)
    {
        Guid? customerId = null;
        Guid? sellerId = null;
        Guid? storeId = null;

        if (roles.Contains("Customer"))
        {
            try { customerId = await gulafshanClient.GetCustomerId(userId); }
            catch { }
        }

        // GetSellerIds faqat Active sotuvchini qaytaradi — muvaffaqiyat = token "Seller" rolini oladi.
        try
        {
            var ids = await gulafshanClient.GetSellerIds(userId);
            sellerId = ids.SellerId;
            storeId = ids.StoreId;
            if (!roles.Contains("Seller"))
                roles.Add("Seller");
        }
        catch { }

        return (customerId, sellerId, storeId);
    }
}
