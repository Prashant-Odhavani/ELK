using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace ElkPoc.Shared.Middleware;

public sealed class CorrelationIdMiddleware
{
    private static readonly string[] CorrelationIdHeaders = {
        "X-Correlation-ID",
        "X-Request-ID", 
        "X-Trace-ID",
        "Request-ID"
    };
    
    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrGenerateCorrelationId(context);
        
        context.Response.Headers["X-Correlation-ID"] = correlationId;
        
        // Push to Serilog LogContext for this request scope
        using (Serilog.Context.LogContext.PushProperty("correlation.id", correlationId))
        {
            _logger.LogDebug("Request started with correlation ID: {CorrelationId}", correlationId);
            await _next(context);
        }
    }

    private static string GetOrGenerateCorrelationId(HttpContext context)
    {
        foreach (var header in CorrelationIdHeaders)
        {
            if (context.Request.Headers.TryGetValue(header, out var value) && 
                !string.IsNullOrWhiteSpace(value))
            {
                return value.ToString();
            }
        }

        return Guid.NewGuid().ToString("D");
    }
}
