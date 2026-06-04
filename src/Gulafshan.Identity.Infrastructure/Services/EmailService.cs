using Gulafshan.Identity.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Gulafshan.Identity.Infrastructure.Services;

internal sealed class EmailService(ILogger<EmailService> logger) : IEmailService
{
    public Task SendEmailConfirmationAsync(
        string toEmail,
        string fullName,
        string confirmationLink,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Email confirmation link for {Email}: {Link}",
            toEmail,
            confirmationLink);

        return Task.CompletedTask;
    }

    public Task SendPasswordResetAsync(
        string toEmail,
        string fullName,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Password reset link for {Email}: {Link}",
            toEmail,
            resetLink);

        return Task.CompletedTask;
    }
}
