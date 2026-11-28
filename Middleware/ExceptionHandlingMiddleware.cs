using System.Net;
using System.Text.Json;

namespace OnlineShopAssignement.Middleware;

/// <summary>
/// Catches unhandled exceptions and returns a consistent JSON error envelope
/// instead of leaking stack traces to the client.
/// </summary>
public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}",
                context.Request.Method, context.Request.Path);

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";

            var body = JsonSerializer.Serialize(new
            {
                message = "An unexpected error occurred. Please try again later."
            });

            await context.Response.WriteAsync(body);
        }
    }
}
