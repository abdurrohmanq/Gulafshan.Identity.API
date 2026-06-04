using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Register;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Ism-familiya kiritilishi shart.")
            .MaximumLength(100).WithMessage("Ism-familiya 100 belgidan oshmasligi kerak.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email kiritilishi shart.")
            .EmailAddress().WithMessage("Email formati noto'g'ri.")
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Parol kiritilishi shart.")
            .MinimumLength(8).WithMessage("Parol kamida 8 belgidan iborat bo'lishi kerak.")
            .Matches("[A-Z]").WithMessage("Parolda kamida bitta katta harf bo'lishi kerak.")
            .Matches("[0-9]").WithMessage("Parolda kamida bitta raqam bo'lishi kerak.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.Password).WithMessage("Parollar mos kelmadi.");
    }
}
