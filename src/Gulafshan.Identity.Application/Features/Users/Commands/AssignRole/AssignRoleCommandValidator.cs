using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Users.Commands.AssignRole;

public sealed class AssignRoleCommandValidator : AbstractValidator<AssignRoleCommand>
{
    private static readonly string[] AllowedRoles = ["Customer", "Seller", "Admin"];

    public AssignRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => AllowedRoles.Contains(r))
            .WithMessage($"Role faqat quyidagilardan biri bo'lishi mumkin: {string.Join(", ", AllowedRoles)}");
    }
}
