using Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.GoogleAuth;

public sealed record GoogleAuthCommand(string IdToken) : IRequest<Result<AuthenticateResponse>>;
