using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Queries.GetAdmins;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class GetAdminsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/users/admins", async (
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAdminsQuery(), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GetAdmins")
        .WithTags("Users")
        .WithSummary("List Admin and SuperAdmin users (SuperAdmin only)")
        .RequireAuthorization(policy => policy.RequireRole("SuperAdmin"))
        .Produces<IReadOnlyList<AdminResponse>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
