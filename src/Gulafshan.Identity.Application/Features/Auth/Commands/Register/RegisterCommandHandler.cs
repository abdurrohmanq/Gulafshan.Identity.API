using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Register;

internal sealed class RegisterCommandHandler(
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> Handle(
        RegisterCommand request,
        CancellationToken cancellationToken)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result.Failure<RegisterResponse>(DomainErrors.User.EmailAlreadyExists);

        var user = ApplicationUser.Create(request.Email, request.FullName);

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errorDescription = createResult.Errors.First().Description;
            return Result.Failure<RegisterResponse>(
                Error.Validation("Identity.CreateFailed", errorDescription));
        }

        await userManager.AddToRoleAsync(user, "Customer");

        return Result.Success(new RegisterResponse(user.Id, user.Email!));
    }
}
