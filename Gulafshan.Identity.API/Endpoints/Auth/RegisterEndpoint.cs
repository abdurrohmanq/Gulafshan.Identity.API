using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.Register;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class RegisterEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/register", async (
            RegisterCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/v1/users/{result.Value.UserId}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("Register")
        .WithTags("Auth")
        .WithSummary("Yangi foydalanuvchi ro'yxatdan o'tkazish")
        .AllowAnonymous()
        .Produces<RegisterResponse>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
