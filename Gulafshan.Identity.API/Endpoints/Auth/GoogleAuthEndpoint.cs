using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;
using Gulafshan.Identity.Application.Features.Auth.Commands.GoogleAuth;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class GoogleAuthEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/google", async (
            GoogleAuthCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GoogleAuth")
        .WithTags("Auth")
        .WithSummary("Sign in or register via Google")
        .AllowAnonymous()
        .Produces<AuthenticateResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
