using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Commands.RemoveAdmin;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class RemoveAdminEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/users/admins/{userId:guid}", async (
            Guid userId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RemoveAdminCommand(userId), cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("RemoveAdmin")
        .WithTags("Users")
        .WithSummary("Revoke all admin roles from a user (SuperAdmin only)")
        .RequireAuthorization(policy => policy.RequireRole("SuperAdmin"))
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
