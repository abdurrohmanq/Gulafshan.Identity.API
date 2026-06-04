using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Commands.RevokeRole;

public sealed record RevokeRoleCommand(Guid UserId, string Role) : IRequest<Result>;
