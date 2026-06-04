using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Commands.AssignRole;

public sealed record AssignRoleCommand(Guid UserId, string Role) : IRequest<Result>;
