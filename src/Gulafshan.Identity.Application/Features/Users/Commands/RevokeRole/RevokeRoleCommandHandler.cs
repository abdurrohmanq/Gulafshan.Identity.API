using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Commands.RevokeRole;

internal sealed class RevokeRoleCommandHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<RevokeRoleCommand, Result>
{
    public async Task<Result> Handle(RevokeRoleCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null)
            return Result.Failure(DomainErrors.User.NotFound);

        if (!await userManager.IsInRoleAsync(user, request.Role))
            return Result.Failure(Error.Validation("Role.NotAssigned",
                $"Foydalanuvchida '{request.Role}' roli mavjud emas."));

        var result = await userManager.RemoveFromRoleAsync(user, request.Role);
        if (!result.Succeeded)
            return Result.Failure(Error.Validation("Role.RevokeFailed",
                result.Errors.First().Description));

        return Result.Success();
    }
}
