using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetAdminUserIds;

internal sealed class GetAdminUserIdsQueryHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<GetAdminUserIdsQuery, Result<IReadOnlyList<Guid>>>
{
    public async Task<Result<IReadOnlyList<Guid>>> Handle(
        GetAdminUserIdsQuery request,
        CancellationToken cancellationToken)
    {
        var ids = new HashSet<Guid>();
        foreach (var user in await userManager.GetUsersInRoleAsync("Admin"))
            ids.Add(user.Id);
        foreach (var user in await userManager.GetUsersInRoleAsync("SuperAdmin"))
            ids.Add(user.Id);

        return Result.Success<IReadOnlyList<Guid>>(ids.ToList());
    }
}
