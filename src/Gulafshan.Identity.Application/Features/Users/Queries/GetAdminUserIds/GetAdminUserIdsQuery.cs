using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetAdminUserIds;

/// <summary>
/// Admin/SuperAdmin foydalanuvchi id'lari — xizmatlararo (marketplace notification uchun).
/// </summary>
public sealed record GetAdminUserIdsQuery : IRequest<Result<IReadOnlyList<Guid>>>;
