using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.GoogleAuth;

internal sealed class GoogleAuthCommandValidator : AbstractValidator<GoogleAuthCommand>
{
    public GoogleAuthCommandValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty().WithMessage("Google ID token kiritilishi shart.");
    }
}
