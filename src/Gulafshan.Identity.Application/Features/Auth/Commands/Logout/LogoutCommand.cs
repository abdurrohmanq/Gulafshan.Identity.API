using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Logout;

public sealed record LogoutCommand(string AccessTokenJti) : IRequest<Result>;
