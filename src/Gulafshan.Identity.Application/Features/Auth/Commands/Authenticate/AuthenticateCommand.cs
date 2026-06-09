using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;

public sealed record AuthenticateCommand(
    string PhoneNumber,
    string? FullName) : IRequest<Result<AuthenticateResponse>>;

public sealed record AuthenticateResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAtUtc,
    bool IsNewUser);
