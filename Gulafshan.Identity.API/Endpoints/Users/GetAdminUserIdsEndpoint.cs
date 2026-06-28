using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Users.Queries.GetAdminUserIds;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Users;

internal sealed class GetAdminUserIdsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        // Xizmatlararo (internal) — marketplace admin id'larini oladi. Mavjud
        // `sellers/user/{id}` kabi AllowAnonymous: ishonchli ichki tarmoq.
        app.MapGet("/api/v1/users/admin-ids", async (
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAdminUserIdsQuery(), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error.ToProblemDetails();
        })
        .WithName("GetAdminUserIds")
        .WithTags("Users")
        .WithSummary("Internal: Admin/SuperAdmin user ids (service-to-service)")
        .AllowAnonymous()
        .Produces<IReadOnlyList<Guid>>(StatusCodes.Status200OK);
    }
}
