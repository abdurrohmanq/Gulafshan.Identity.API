using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Commands.RemoveAdmin;

internal sealed class RemoveAdminCommandHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUserService currentUserService)
    : IRequestHandler<RemoveAdminCommand, Result>
{
    public async Task<Result> Handle(RemoveAdminCommand request, CancellationToken cancellationToken)
    {
        // O'zini o'chirish — oxirgi SuperAdmin o'zini bloklab qo'yishining oldini oladi.
        if (currentUserService.UserId == request.UserId)
            return Result.Failure(DomainErrors.Admin.CannotRemoveSelf);

        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null)
            return Result.Failure(DomainErrors.User.NotFound);

        var roles = await userManager.GetRolesAsync(user);
        var adminRoles = roles.Where(role => role is "Admin" or "SuperAdmin").ToArray();
        if (adminRoles.Length == 0)
            return Result.Success();

        var result = await userManager.RemoveFromRolesAsync(user, adminRoles);
        if (!result.Succeeded)
            return Result.Failure(
                Error.Validation("Role.RemoveFailed", result.Errors.First().Description));

        return Result.Success();
    }
}
