using Gulafshan.Client;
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
    IGulafshanClient gulafshanClient)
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

        var (customerId, sellerId, storeId) = await FetchIdentityIdsAsync(user.Id, roles);

        var newAccessToken = jwtTokenGenerator.GenerateAccessToken(user, roles, customerId, sellerId, storeId);
        var newRawRefreshToken = jwtTokenGenerator.GenerateRefreshToken();

        var newRefreshTokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(newRawRefreshToken)));

        user.SetRefreshToken(newRefreshTokenHash, jwtTokenGenerator.GetRefreshTokenExpiry());

        await userManager.UpdateAsync(user);

        return Result.Success(new RefreshTokenResponse(
            newAccessToken,
            newRawRefreshToken,
            jwtTokenGenerator.GetAccessTokenExpiry()));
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
