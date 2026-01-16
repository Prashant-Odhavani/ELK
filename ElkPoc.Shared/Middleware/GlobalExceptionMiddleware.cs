using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Text.Json;
using Serilog;

namespace ElkPoc.Shared.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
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
        // Log the exception with ECS-compliant structure
        var errorId = Guid.NewGuid().ToString();
        
        var errorDetails = new
        {
            error = new
            {
                id = errorId,
                type = exception.GetType().FullName,
                message = exception.Message,
                stack_trace = exception.StackTrace
            },
            @event = new
            {
                kind = "error",
                category = new[] { "web" },
                type = new[] { "error" },
                action = "unhandled_exception"
            },
            url = new
            {
                path = context.Request.Path.Value,
                query = context.Request.QueryString.Value
            },
            http = new
            {
                request = new
                {
                    method = context.Request.Method.ToUpperInvariant()
                }
            }
        };

        Log.ForContext("ErrorData", errorDetails, destructureObjects: true)
           .ForContext("error.id", errorId)
           .ForContext("error.type", exception.GetType().FullName)
           .ForContext("error.message", exception.Message)
           .ForContext("url.path", context.Request.Path.Value)
           .ForContext("http.request.method", context.Request.Method)
           .Error(exception, "Unhandled exception occurred. Error ID: {ErrorId}", errorId);

        // Determine status code based on exception type
        var (statusCode, message) = GetErrorResponse(exception);

        var response = new
        {
            error = new
            {
                id = errorId,
                message = message,
                timestamp = DateTimeOffset.UtcNow
            }
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private static (HttpStatusCode statusCode, string message) GetErrorResponse(Exception exception)
    {
        return exception switch
        {
            ArgumentNullException => (HttpStatusCode.BadRequest, "Required parameter is missing"),
            ArgumentException => (HttpStatusCode.BadRequest, "Invalid request parameters"),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Authentication required"),
            NotImplementedException => (HttpStatusCode.NotImplemented, "Feature not implemented"),
            TimeoutException => (HttpStatusCode.RequestTimeout, "Request timeout"),
            TaskCanceledException => (HttpStatusCode.RequestTimeout, "Request was cancelled"),
            _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred")
        };
    }
}
