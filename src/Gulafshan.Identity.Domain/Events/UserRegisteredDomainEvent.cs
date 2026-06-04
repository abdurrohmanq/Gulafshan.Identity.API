using Gulafshan.Identity.Domain.Primitives;

namespace Gulafshan.Identity.Domain.Events;

public sealed record UserRegisteredDomainEvent(
    Guid UserId,
    string Email) : IDomainEvent;
