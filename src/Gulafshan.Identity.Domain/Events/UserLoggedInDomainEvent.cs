using Gulafshan.Identity.Domain.Primitives;

namespace Gulafshan.Identity.Domain.Events;

public sealed record UserLoggedInDomainEvent(Guid UserId) : IDomainEvent;
