using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Commands.CreateAdmin;

internal sealed class CreateAdminCommandHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<CreateAdminCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateAdminCommand request, CancellationToken cancellationToken)
    {
        var existing = await userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return Result.Failure<Guid>(DomainErrors.User.EmailAlreadyExists);

        var user = ApplicationUser.Create(request.Email, request.FullName);
        user.EmailConfirmed = true;

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return Result.Failure<Guid>(
                Error.Validation("Identity.CreateFailed", createResult.Errors.First().Description));

        var roleResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
            return Result.Failure<Guid>(
                Error.Validation("Role.AssignFailed", roleResult.Errors.First().Description));

        return Result.Success(user.Id);
    }
}
