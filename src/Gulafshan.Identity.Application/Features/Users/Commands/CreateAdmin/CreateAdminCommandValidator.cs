using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Users.Commands.CreateAdmin;

public sealed class CreateAdminCommandValidator : AbstractValidator<CreateAdminCommand>
{
    private static readonly string[] AllowedRoles = ["Admin", "SuperAdmin"];

    public CreateAdminCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8);

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(role => AllowedRoles.Contains(role))
            .WithMessage($"Role faqat quyidagilardan biri bo'lishi mumkin: {string.Join(", ", AllowedRoles)}");
    }
}
