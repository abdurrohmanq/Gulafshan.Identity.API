using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Errors;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.ConfirmEmail;

internal sealed class ConfirmEmailCommandHandler(
    UserManager<ApplicationUser> userManager)
    : IRequestHandler<ConfirmEmailCommand, Result>
{
    public async Task<Result> Handle(
        ConfirmEmailCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null)
            return Result.Failure(DomainErrors.User.NotFound);

        var confirmResult = await userManager.ConfirmEmailAsync(user, request.Token);
        if (!confirmResult.Succeeded)
        {
            var errorDescription = confirmResult.Errors.First().Description;
            return Result.Failure(Error.Validation("Identity.ConfirmEmailFailed", errorDescription));
        }

        return Result.Success();
    }
}
