using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.Infrastructure.Authentication;
using Microsoft.IdentityModel.Tokens;

namespace Gulafshan.Identity.API.Endpoints.WellKnown;

internal sealed class JwksEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/.well-known/jwks.json", (IRsaKeyProvider rsaKeyProvider) =>
        {
            var pub = rsaKeyProvider.GetPublicParameters();

            return Results.Json(new
            {
                keys = new[]
                {
                    new
                    {
                        kty = "RSA",
                        use = "sig",
                        kid = rsaKeyProvider.KeyId,
                        alg = "RS256",
                        n   = Base64UrlEncoder.Encode(pub.Modulus!),
                        e   = Base64UrlEncoder.Encode(pub.Exponent!)
                    }
                }
            });
        })
        .WithName("Jwks")
        .WithTags("Discovery")
        .WithSummary("JSON Web Key Set — RSA public signing keys")
        .AllowAnonymous()
        .Produces(StatusCodes.Status200OK);
    }
}
