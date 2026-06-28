namespace Gulafshan.Identity.Application.Features.Users.Queries.GetAdmins;

public sealed record AdminResponse(
    Guid Id,
    string FullName,
    string Email,
    IReadOnlyList<string> Roles,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);
