using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.ConfirmEmail;

public sealed record ConfirmEmailCommand(Guid UserId, string Token) : IRequest<Result>;
