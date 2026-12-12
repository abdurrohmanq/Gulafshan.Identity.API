using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.ForgotPassword;

internal sealed class ForgotPasswordCommandHandler(
    UserManager<ApplicationUser> userManager,
    IEmailService emailService)
    : IRequestHandler<ForgotPasswordCommand, Result>
{
    public async Task<Result> Handle(
        ForgotPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        // Always return success — don't reveal whether the email exists
        if (user is null || !user.IsActive)
            return Result.Success();

        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetLink = $"https://gulafshon.uz/reset-password?token={Uri.EscapeDataString(resetToken)}&email={Uri.EscapeDataString(user.Email!)}";

        await emailService.SendPasswordResetAsync(
            user.Email!,
            user.FullName,
            resetLink,
            cancellationToken);

        return Result.Success();
    }
}
