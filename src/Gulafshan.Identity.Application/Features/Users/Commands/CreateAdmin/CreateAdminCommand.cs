using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Commands.CreateAdmin;

/// <summary>Yangi admin/super-admin foydalanuvchi yaratadi (SuperAdmin uchun).</summary>
public sealed record CreateAdminCommand(
    string FullName,
    string Email,
    string Password,
    string Role) : IRequest<Result<Guid>>;
