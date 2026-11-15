using Gulafshan.Identity.API.Common;
using Gulafshan.Identity.API.Extensions;
using Gulafshan.Identity.API.Services;
using Gulafshan.Identity.Application.Features.Auth.Commands.Authenticate;
using MediatR;

namespace Gulafshan.Identity.API.Endpoints.Auth;

internal sealed class TelegramLoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/auth/telegram/start", (StartTelegramLogin request, TelegramLoginService login) =>
        {
            if (!login.Ready) return Results.Problem("Telegram orqali kirish sozlanmagan.", statusCode: 503);
            var challenge = login.Start(request.PhoneNumber);
            return challenge is null ? Results.BadRequest(new { detail = "Telefon raqami noto'g'ri yoki xizmat band." }) : Results.Ok(new { session = challenge.Value.Session, telegramUrl = challenge.Value.Link, expiresInSeconds = 300 });
        }).AllowAnonymous().RequireRateLimiting("auth");

        app.MapPost("/api/v1/auth/telegram/complete", async (CompleteTelegramLogin request, TelegramLoginService login, ISender sender, CancellationToken ct) =>
        {
            var (status, phone) = login.Consume(request.Session);
            if (status == "pending") return Results.Accepted();
            if (phone is null) return Results.BadRequest(new { detail = "Tasdiqlash muddati tugadi. Qaytadan urinib ko'ring." });
            var result = await sender.Send(new AuthenticateCommand(phone, null), ct);
            return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblemDetails();
        }).AllowAnonymous().RequireRateLimiting("telegram-poll");
    }
    private sealed record StartTelegramLogin(string? PhoneNumber);
    private sealed record CompleteTelegramLogin(string? Session);
}
