using System.Diagnostics;
using System.Text.Json;
using Application.Common;
using Domain.Exceptions;

namespace API.Middleware;

/// <summary>
/// Global exception handling middleware translating domain and unhandled exceptions into consistent JSON error responses.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        var (statusCode, title, message, errors) = exception switch
        {
            ValidationException validationEx => (
                validationEx.StatusCode,
                "Validation Error",
                validationEx.Message,
                validationEx.Errors),
            NotFoundException notFoundEx => (
                notFoundEx.StatusCode,
                "Resource Not Found",
                notFoundEx.Message,
                null),
            ConflictException conflictEx => (
                conflictEx.StatusCode,
                "Conflict",
                conflictEx.Message,
                null),
            UnauthorizedException unauthorizedEx => (
                unauthorizedEx.StatusCode,
                "Unauthorized",
                unauthorizedEx.Message,
                null),
            DomainException domainEx => (
                domainEx.StatusCode,
                "Domain Error",
                domainEx.Message,
                null),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                _environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred while processing your request.",
                (IReadOnlyDictionary<string, string[]>?)null)
        };

        if (statusCode >= 500)
        {
            _logger.LogError(exception, "Unhandled exception occurred. TraceId: {TraceId}", traceId);
        }
        else
        {
            _logger.LogWarning("Handled exception ({StatusCode}): {Message}. TraceId: {TraceId}",
                statusCode, exception.Message, traceId);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = new ErrorResponse
        {
            StatusCode = statusCode,
            Title = title,
            Message = message,
            TraceId = traceId,
            Errors = errors,
            TimestampUtc = DateTime.UtcNow
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
