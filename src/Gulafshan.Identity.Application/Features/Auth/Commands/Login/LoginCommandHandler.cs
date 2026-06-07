using Gulafshan.Client;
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
    IDateTimeProvider dateTimeProvider,
    IGulafshanClient gulafshanClient)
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

        var (customerId, sellerId, storeId) = await FetchIdentityIdsAsync(user.Id, roles);

        var accessToken = jwtTokenGenerator.GenerateAccessToken(user, roles, customerId, sellerId, storeId);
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
