using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetCurrentUser;

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserResponse>>;

public sealed record CurrentUserResponse(
    Guid Id,
    string FullName,
    string Email,
    IList<string> Roles,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);
