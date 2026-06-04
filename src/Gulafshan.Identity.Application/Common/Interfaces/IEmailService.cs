namespace Gulafshan.Identity.Application.Common.Interfaces;

public interface IEmailService
{
    Task SendEmailConfirmationAsync(
        string toEmail,
        string fullName,
        string confirmationLink,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetAsync(
        string toEmail,
        string fullName,
        string resetLink,
        CancellationToken cancellationToken = default);
}
