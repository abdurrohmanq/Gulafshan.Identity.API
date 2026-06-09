using System.Security.Claims;
using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.Application.Features.Auth.Commands.Logout;
using MediatR;
using Microsoft.AspNetCore.Authorization;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/logout", async (
            HttpContext httpContext,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var jti = httpContext.User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)
                ?? string.Empty;

            var result = await sender.Send(new LogoutCommand(jti), cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : result.Error.ToProblemDetails();
        })
        .WithName("Logout")
        .WithTags("Auth")
        .WithSummary("Sign out and revoke tokens")
        .RequireAuthorization()
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
