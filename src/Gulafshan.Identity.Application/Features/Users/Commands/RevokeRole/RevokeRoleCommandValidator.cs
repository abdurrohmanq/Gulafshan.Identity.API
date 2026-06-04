using FluentValidation;

namespace Gulafshan.Identity.Application.Features.Users.Commands.RevokeRole;

public sealed class RevokeRoleCommandValidator : AbstractValidator<RevokeRoleCommand>
{
    private static readonly string[] AllowedRoles = ["Customer", "Seller", "Admin"];

    public RevokeRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => AllowedRoles.Contains(r))
            .WithMessage($"Role faqat quyidagilardan biri bo'lishi mumkin: {string.Join(", ", AllowedRoles)}");
    }
}
