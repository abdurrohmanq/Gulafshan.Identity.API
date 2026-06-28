using Gulafshan.Identity.Domain.Entities;
using Gulafshan.Identity.Domain.Primitives;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetAdmins;

internal sealed class GetAdminsQueryHandler(UserManager<ApplicationUser> userManager)
    : IRequestHandler<GetAdminsQuery, Result<IReadOnlyList<AdminResponse>>>
{
    public async Task<Result<IReadOnlyList<AdminResponse>>> Handle(
        GetAdminsQuery request,
        CancellationToken cancellationToken)
    {
        // Admin va SuperAdmin rolidagilarni yig'amiz (bir foydalanuvchi ikkalasida ham bo'lishi mumkin).
        var byId = new Dictionary<Guid, ApplicationUser>();
        foreach (var user in await userManager.GetUsersInRoleAsync("Admin"))
            byId[user.Id] = user;
        foreach (var user in await userManager.GetUsersInRoleAsync("SuperAdmin"))
            byId[user.Id] = user;

        var admins = new List<AdminResponse>(byId.Count);
        foreach (var user in byId.Values.OrderBy(u => u.CreatedAtUtc))
        {
            var roles = await userManager.GetRolesAsync(user);
            admins.Add(new AdminResponse(
                user.Id,
                user.FullName,
                user.Email!,
                roles.Where(r => r is "Admin" or "SuperAdmin").ToArray(),
                user.CreatedAtUtc,
                user.LastLoginAtUtc));
        }

        return Result.Success<IReadOnlyList<AdminResponse>>(admins);
    }
}
