using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Commands.AssignRole;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class AssignRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/users/{userId:guid}/roles", async (
            Guid userId,
            AssignRoleRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new AssignRoleCommand(userId, request.Role), cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("AssignRole")
        .WithTags("Users")
        .WithSummary("Foydalanuvchiga rol berish (faqat Admin)")
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}

internal sealed record AssignRoleRequest(string Role);
