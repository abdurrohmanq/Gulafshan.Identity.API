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
    IDateTimeProvider dateTimeProvider,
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

        var expiryUtc = dateTimeProvider.UtcNow.AddDays(7);
        user.SetRefreshToken(newRefreshTokenHash, expiryUtc);

        await userManager.UpdateAsync(user);

        return Result.Success(new RefreshTokenResponse(
            newAccessToken,
            newRawRefreshToken,
            dateTimeProvider.UtcNow.AddMinutes(15)));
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
