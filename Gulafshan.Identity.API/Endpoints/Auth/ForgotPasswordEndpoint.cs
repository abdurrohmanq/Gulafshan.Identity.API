using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.ForgotPassword;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class ForgotPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/forgot-password", async (
            ForgotPasswordCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Ok()
                : result.Error.ToProblemDetails();
        })
        .WithName("ForgotPassword")
        .WithTags("Auth")
        .WithSummary("Request a password reset link")
        .AllowAnonymous()
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
