using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Commands.CreateAdmin;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class CreateAdminEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/users/admins", async (
            CreateAdminRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new CreateAdminCommand(request.FullName, request.Email, request.Password, request.Role),
                cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/v1/users/admins/{result.Value}", result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("CreateAdmin")
        .WithTags("Users")
        .WithSummary("Create a new Admin/SuperAdmin user (SuperAdmin only)")
        .RequireAuthorization(policy => policy.RequireRole("SuperAdmin"))
        .Produces<Guid>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}

internal sealed record CreateAdminRequest(string FullName, string Email, string Password, string Role);
