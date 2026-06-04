using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Commands.AssignRole;

internal sealed class AssignRoleCommandHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<AssignRoleCommand, Result>
{
    public async Task<Result> Handle(AssignRoleCommand request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null)
            return Result.Failure(DomainErrors.User.NotFound);

        if (await userManager.IsInRoleAsync(user, request.Role))
            return Result.Failure(Error.Conflict("Role.AlreadyAssigned",
                $"Foydalanuvchida '{request.Role}' roli allaqachon mavjud."));

        var result = await userManager.AddToRoleAsync(user, request.Role);
        if (!result.Succeeded)
            return Result.Failure(Error.Validation("Role.AssignFailed",
                result.Errors.First().Description));

        return Result.Success();
    }
}
