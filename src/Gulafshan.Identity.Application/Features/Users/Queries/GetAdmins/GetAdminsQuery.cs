using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Queries.GetAdmins;

/// <summary>Admin va SuperAdmin rolidagi foydalanuvchilar ro'yxati (SuperAdmin uchun).</summary>
public sealed record GetAdminsQuery : IRequest<Result<IReadOnlyList<AdminResponse>>>;
