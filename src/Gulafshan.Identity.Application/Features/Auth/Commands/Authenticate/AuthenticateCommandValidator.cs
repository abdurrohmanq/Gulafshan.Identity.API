using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;

internal sealed class AuthenticateCommandValidator : AbstractValidator<AuthenticateCommand>
{
    public AuthenticateCommandValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Telefon raqam kiritilishi shart.")
            .Matches(@"^\+?[1-9]\d{7,14}$").WithMessage("Telefon raqam formati noto'g'ri (masalan: +998901234567).");

        When(x => x.FullName is not null, () =>
        {
            RuleFor(x => x.FullName)
                .MaximumLength(100).WithMessage("Ism-familiya 100 ta belgidan oshmasligi kerak.");
        });
    }
}
