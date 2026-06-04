using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Commands.RevokeRole;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class RevokeRoleEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/v1/users/{userId:guid}/roles/{role}", async (
            Guid userId,
            string role,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokeRoleCommand(userId, role), cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("RevokeRole")
        .WithTags("Users")
        .WithSummary("Foydalanuvchidan rol olish (faqat Admin)")
        .RequireAuthorization(policy => policy.RequireRole("Admin"))
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
