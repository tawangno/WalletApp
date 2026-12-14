using System.Text.Json;
using WalletApp.API.Common;

namespace WalletApp.API.Middleware;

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
            var correlationId = context.Items["CorrelationId"]?.ToString();
            logger.LogError(ex, "Unhandled exception. CorrelationId: {CorrelationId}", correlationId);
            await WriteErrorResponse(context, ex, correlationId);
        }
    }

    private static async Task WriteErrorResponse(HttpContext context, Exception ex, string? correlationId)
    {
        context.Response.ContentType = "application/json";

        // DomainException must be checked before InvalidOperationException (which is too broad)
        (int statusCode, string message) = ex switch
        {
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            KeyNotFoundException        => (StatusCodes.Status404NotFound, ex.Message),
            ConcurrencyConflictException    => (StatusCodes.Status409Conflict, ex.Message),
            IdempotencyKeyMismatchException => (StatusCodes.Status422UnprocessableEntity, ex.Message),
            DomainException            => (StatusCodes.Status400BadRequest, ex.Message),
            InvalidOperationException  => (StatusCodes.Status400BadRequest, ex.Message),
            ArgumentException          => (StatusCodes.Status400BadRequest, ex.Message),
            _                          => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        context.Response.StatusCode = statusCode;

        var response = ApiResponse<object>.Fail(message, correlationId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
    }
}
