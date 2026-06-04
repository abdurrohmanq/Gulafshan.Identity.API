using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetCurrentUser;

internal sealed class GetCurrentUserQueryHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserResponse>>
{
    public async Task<Result<CurrentUserResponse>> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        if (currentUserService.UserId is null)
            return Result.Failure<CurrentUserResponse>(DomainErrors.User.NotFound);

        var user = await userManager.FindByIdAsync(currentUserService.UserId.Value.ToString());
        if (user is null)
            return Result.Failure<CurrentUserResponse>(DomainErrors.User.NotFound);

        var roles = await userManager.GetRolesAsync(user);

        return Result.Success(new CurrentUserResponse(
            user.Id,
            user.FullName,
            user.Email!,
            roles,
            user.CreatedAtUtc,
            user.LastLoginAtUtc));
    }
}
