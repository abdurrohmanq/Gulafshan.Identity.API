namespace Gulafshan.Identity.Application.Common.Interfaces;

public interface IGoogleTokenValidator
{
    Task<GoogleTokenPayload?> ValidateAsync(string idToken, CancellationToken cancellationToken = default);
}

public sealed record GoogleTokenPayload(
    string Subject,
    string Email,
    string? Name);
