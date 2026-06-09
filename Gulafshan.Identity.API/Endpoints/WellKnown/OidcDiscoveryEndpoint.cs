using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace Gulafshan.Identity.API.Endpoints.WellKnown;

internal sealed class OidcDiscoveryEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/.well-known/openid-configuration", (IOptions<JwtSettings> jwtSettings) =>
        {
            var issuer = jwtSettings.Value.Issuer;

            return Results.Json(new
            {
                issuer,
                jwks_uri                              = $"{issuer}/.well-known/jwks.json",
                token_endpoint                        = $"{issuer}/api/v1/auth/authenticate",
                response_types_supported              = new[] { "token" },
                subject_types_supported               = new[] { "public" },
                id_token_signing_alg_values_supported = new[] { "RS256" },
                scopes_supported                      = new[] { "openid" },
                claims_supported                      = new[]
                {
                    "sub", "iss", "aud", "exp", "iat", "jti",
                    "fullName", "customerId", "sellerId", "storeId"
                }
            });
        })
        .WithName("OidcDiscovery")
        .WithTags("Discovery")
        .WithSummary("OpenID Connect discovery document")
        .AllowAnonymous()
        .Produces(StatusCodes.Status200OK);
    }
}
