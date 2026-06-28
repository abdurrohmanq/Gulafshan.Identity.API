using Gulafshan.Identity.Domain.Primitives;
using MediatR;

namespace Gulafshan.Identity.Application.Features.Users.Commands.RemoveAdmin;

/// <summary>Foydalanuvchidan barcha admin rollarini (Admin + SuperAdmin) olib tashlaydi.</summary>
public sealed record RemoveAdminCommand(Guid UserId) : IRequest<Result>;
