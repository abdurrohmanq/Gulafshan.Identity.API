using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.ResetPassword;

public sealed class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress();

        RuleFor(x => x.Token)
            .NotEmpty();

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8).WithMessage("Parol kamida 8 belgidan iborat bo'lishi kerak.")
            .Matches("[A-Z]").WithMessage("Parolda kamida bitta katta harf bo'lishi kerak.")
            .Matches("[0-9]").WithMessage("Parolda kamida bitta raqam bo'lishi kerak.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Parollar mos kelmadi.");
    }
}
