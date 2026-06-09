using Google.Apis.Auth;
using Gulafshan.Identity.Application.Common.Interfaces;
using Gulafshan.Identity.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace Gulafshan.Identity.Infrastructure.Services;

internal sealed class GoogleTokenValidator(IOptions<GoogleSettings> options) : IGoogleTokenValidator
{
    private readonly GoogleSettings _settings = options.Value;

    public async Task<GoogleTokenPayload?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = [_settings.ClientId]
                });

            return new GoogleTokenPayload(payload.Subject, payload.Email, payload.Name);
        }
        catch
        {
            return null;
        }
    }
}
