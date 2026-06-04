using Gulafshan.Identity.Domain.Primitives;
using Microsoft.AspNetCore.Mvc;

namespace Gulafshan.Identity.API.Extensions;

public static class ErrorExtensions
{
    public static IResult ToProblemDetails(this Error error)
    {
        var statusCode = error.Code switch
        {
            var c when c.StartsWith("NotFound.") => StatusCodes.Status404NotFound,
            var c when c.StartsWith("Validation.") => StatusCodes.Status400BadRequest,
            var c when c.StartsWith("Conflict.") => StatusCodes.Status409Conflict,
            var c when c.StartsWith("Unauthorized.") => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(statusCode),
            Detail = error.Description,
            Extensions = { ["errorCode"] = error.Code }
        };

        return Results.Problem(problemDetails);
    }

    private static string GetTitle(int statusCode) => statusCode switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        404 => "Not Found",
        409 => "Conflict",
        _ => "Internal Server Error"
    };
}
