using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.Login;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class LoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/login", async (
            LoginCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("Login")
        .WithTags("Auth")
        .WithSummary("Sign in with email and password")
        .AllowAnonymous()
        .Produces<LoginResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
