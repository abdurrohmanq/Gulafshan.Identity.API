using Gulafshan.Identity.Domain.Events;
using Gulafshan.Identity.Domain.Primitives;
using Microsoft.AspNetCore.Identity;

namespace Gulafshan.Identity.Domain.Entities;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    private ApplicationUser() { }

    public string FullName { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    public string? RefreshTokenHash { get; private set; }
    public DateTime? RefreshTokenExpiryUtc { get; private set; }

    public IReadOnlyList<IDomainEvent> GetDomainEvents() => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();

    public static ApplicationUser Create(string email, string fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            UserName = email.ToLowerInvariant(),
            NormalizedEmail = email.ToUpperInvariant(),
            NormalizedUserName = email.ToUpperInvariant(),
            FullName = fullName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };

        user._domainEvents.Add(new UserRegisteredDomainEvent(user.Id, email));
        return user;
    }

    public static ApplicationUser CreateWithPhone(string phoneNumber, string? fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            PhoneNumber = phoneNumber,
            UserName = phoneNumber,
            NormalizedUserName = phoneNumber.ToUpperInvariant(),
            FullName = fullName?.Trim() ?? string.Empty,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };

        user._domainEvents.Add(new UserRegisteredDomainEvent(user.Id, phoneNumber));
        return user;
    }

    public static ApplicationUser CreateWithGoogle(string email, string? fullName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email.ToLowerInvariant(),
            UserName = email.ToLowerInvariant(),
            NormalizedEmail = email.ToUpperInvariant(),
            NormalizedUserName = email.ToUpperInvariant(),
            FullName = fullName?.Trim() ?? string.Empty,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
        };

        user._domainEvents.Add(new UserRegisteredDomainEvent(user.Id, email));
        return user;
    }

    public void SetRefreshToken(string tokenHash, DateTime expiryUtc)
    {
        RefreshTokenHash = tokenHash;
        RefreshTokenExpiryUtc = expiryUtc;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RecordLogin()
    {
        LastLoginAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
        _domainEvents.Add(new UserLoggedInDomainEvent(Id));
    }

    public void RevokeRefreshToken()
    {
        RefreshTokenHash = null;
        RefreshTokenExpiryUtc = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool IsRefreshTokenValid(string tokenHash) =>
        RefreshTokenHash == tokenHash &&
        RefreshTokenExpiryUtc.HasValue &&
        RefreshTokenExpiryUtc.Value > DateTime.UtcNow;
}
