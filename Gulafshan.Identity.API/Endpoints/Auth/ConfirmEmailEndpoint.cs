using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.ConfirmEmail;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class ConfirmEmailEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/auth/confirm-email", async (
            Guid userId,
            string token,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ConfirmEmailCommand(userId, token), cancellationToken);

            return result.IsSuccess
                ? Results.Ok("Email muvaffaqiyatli tasdiqlandi.")
                : result.Error.ToProblemDetails();
        })
        .WithName("ConfirmEmail")
        .WithTags("Auth")
        .WithSummary("Confirm email address")
        .AllowAnonymous()
        .Produces(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
