using ElkPoc.Shared.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using System.Diagnostics;
using System.Text.Json;

namespace ElkPoc.Shared.Middleware;

public sealed class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
    private readonly LoggingConfiguration _loggingConfig;

    public RequestResponseLoggingMiddleware(
        RequestDelegate next, 
        ILogger<RequestResponseLoggingMiddleware> logger,
        IOptions<LoggingConfiguration> loggingConfig)
    {
        _next = next;
        _logger = logger;
        _loggingConfig = loggingConfig.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        
        var requestBody = await CaptureRequestBodyAsync(context);
        var originalResponseBodyStream = context.Response.Body;
        
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);
            
            stopwatch.Stop();
            
            var responseBody = await CaptureResponseBodyAsync(context, originalResponseBodyStream);
            
            await LogRequestCompletionAsync(context, stopwatch.ElapsedMilliseconds, requestBody, responseBody);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            await LogRequestExceptionAsync(context, stopwatch.ElapsedMilliseconds, requestBody, ex);
            throw;
        }
        finally
        {
            context.Response.Body = originalResponseBodyStream;
        }
    }

    private async Task<string?> CaptureRequestBodyAsync(HttpContext context)
    {
        if (!_loggingConfig.IncludeRequestBody || 
            context.Request.ContentLength == 0 ||
            !IsJsonContent(context.Request.ContentType))
        {
            return null;
        }

        context.Request.EnableBuffering();
        var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
        context.Request.Body.Position = 0;
        return body;
    }

    private async Task<string?> CaptureResponseBodyAsync(HttpContext context, Stream originalResponseBodyStream)
    {
        var responseBodyStream = context.Response.Body;
        
        if (!_loggingConfig.IncludeResponseBody)
        {
            responseBodyStream.Position = 0;
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
            return null;
        }

        responseBodyStream.Position = 0;
        var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();
        responseBodyStream.Position = 0;
        await responseBodyStream.CopyToAsync(originalResponseBodyStream);
        
        return responseBody;
    }

    private Task LogRequestCompletionAsync(
        HttpContext context, 
        long durationMs, 
        string? requestBody, 
        string? responseBody)
    {
        var logLevel = durationMs > _loggingConfig.PerformanceThresholdMs 
            ? LogLevel.Warning 
            : LogLevel.Information;

        var logData = new
        {
            // ECS HTTP fields
            url = new
            {
                path = context.Request.Path.Value,
                query = context.Request.QueryString.Value,
                full = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}"
            },
            http = new
            {
                request = new
                {
                    method = context.Request.Method.ToUpperInvariant(),
                    body = requestBody is not null ? GetSafeJsonObject(requestBody) : null
                },
                response = new
                {
                    status_code = context.Response.StatusCode,
                    body = responseBody is not null ? GetSafeJsonObject(responseBody) : null
                }
            },
            user_agent = new
            {
                original = context.Request.Headers.UserAgent.ToString()
            },
            client = new
            {
                ip = context.Connection.RemoteIpAddress?.ToString(),
                port = context.Connection.RemotePort
            },
            // ECS Event fields
            @event = new
            {
                duration = durationMs * 1_000_000, // Convert to nanoseconds for ECS compliance
                kind = "event",
                category = new[] { "web" },
                type = new[] { "info" },
                action = "http_request"
            }
        };

        var message = logLevel == LogLevel.Warning 
            ? "Slow HTTP request completed in {Duration}ms"
            : "HTTP request completed in {Duration}ms";

        _logger.Log(logLevel, message, durationMs);
        
        // Log structured data separately to maintain clean message templates
        Log.ForContext("HttpRequestData", logData, destructureObjects: true)
           .ForContext("event.duration", durationMs * 1_000_000)
           .ForContext("http.request.method", context.Request.Method)
           .ForContext("http.response.status_code", context.Response.StatusCode)
           .ForContext("url.path", context.Request.Path.Value)
           .Information("HTTP request processed");
           
        return Task.CompletedTask;
    }

    private Task LogRequestExceptionAsync(
        HttpContext context, 
        long durationMs, 
        string? requestBody, 
        Exception exception)
    {
        var logData = new
        {
            url = new
            {
                path = context.Request.Path.Value,
                query = context.Request.QueryString.Value,
                full = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}"
            },
            http = new
            {
                request = new
                {
                    method = context.Request.Method.ToUpperInvariant(),
                    body = requestBody is not null ? GetSafeJsonObject(requestBody) : null
                }
            },
            @event = new
            {
                duration = durationMs * 1_000_000,
                kind = "event",
                category = new[] { "web" },
                type = new[] { "error" },
                action = "http_request_error"
            },
            error = new
            {
                type = exception.GetType().FullName,
                message = exception.Message,
                stack_trace = exception.StackTrace
            }
        };

        Log.ForContext("HttpRequestData", logData, destructureObjects: true)
           .ForContext("event.duration", durationMs * 1_000_000)
           .ForContext("http.request.method", context.Request.Method)
           .ForContext("url.path", context.Request.Path.Value)
           .ForContext("error.type", exception.GetType().FullName)
           .ForContext("error.message", exception.Message)
           .Error(exception, "HTTP request failed after {Duration}ms", durationMs);
           
        return Task.CompletedTask;
    }

    private static object? GetSafeJsonObject(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch
        {
            return json;
        }
    }

    private static bool IsJsonContent(string? contentType)
    {
        return contentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true;
    }
}
