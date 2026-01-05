using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Diagnostics;

namespace ElkPoc.Api.Controllers;

/// <summary>
/// Sample controller demonstrating structured logging patterns for ELK Stack
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SampleController : ControllerBase
{
    private readonly ILogger<SampleController> _logger;

    public SampleController(ILogger<SampleController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Demonstrates successful operation logging
    /// </summary>
    [HttpGet("success")]
    public async Task<IActionResult> GetSuccessAsync()
    {
        using var activity = Activity.Current?.Source.StartActivity("SampleController.GetSuccess");
        
        // Simulate some async work
        await Task.Delay(Random.Shared.Next(50, 200));
        
        var responseData = new
        {
            Id = Guid.NewGuid(),
            Message = "Operation completed successfully",
            Timestamp = DateTimeOffset.UtcNow,
            ProcessedBy = Environment.MachineName
        };

        // Log business event with structured data
        Log.ForContext("business.operation", "get_success")
           .ForContext("business.outcome", "success")
           .ForContext("data.response", responseData, destructureObjects: true)
           .Information("Success operation completed for entity {EntityId}", responseData.Id);

        return Ok(responseData);
    }

    /// <summary>
    /// Demonstrates controlled error logging
    /// </summary>
    [HttpGet("error")]
    public IActionResult GetError()
    {
        using var activity = Activity.Current?.Source.StartActivity("SampleController.GetError");
        
        // Log before throwing to demonstrate controlled error logging
        Log.ForContext("business.operation", "get_error")
           .ForContext("business.outcome", "error")
           .ForContext("error.category", "simulation")
           .Warning("Simulating controlled error scenario");

        throw new InvalidOperationException("This is a simulated error for ELK demonstration purposes");
    }

    /// <summary>
    /// Demonstrates performance-sensitive operation logging
    /// </summary>
    [HttpGet("performance")]
    public async Task<IActionResult> GetPerformanceAsync()
    {
        using var activity = Activity.Current?.Source.StartActivity("SampleController.GetPerformance");
        
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Simulate CPU-intensive work
            await SimulateHeavyWorkAsync();
            
            stopwatch.Stop();
            
            var responseData = new
            {
                ProcessingTimeMs = stopwatch.ElapsedMilliseconds,
                ItemsProcessed = 1000,
                Status = "Completed"
            };

            // Log performance metrics
            Log.ForContext("business.operation", "heavy_processing")
               .ForContext("business.outcome", "success")
               .ForContext("performance.duration_ms", stopwatch.ElapsedMilliseconds)
               .ForContext("performance.items_processed", 1000)
               .Information("Heavy processing completed in {DurationMs}ms", stopwatch.ElapsedMilliseconds);

            return Ok(responseData);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            
            // Log performance failure
            Log.ForContext("business.operation", "heavy_processing")
               .ForContext("business.outcome", "failure")
               .ForContext("performance.duration_ms", stopwatch.ElapsedMilliseconds)
               .Error(ex, "Heavy processing failed after {DurationMs}ms", stopwatch.ElapsedMilliseconds);
            
            throw;
        }
    }

    /// <summary>
    /// Demonstrates validation error handling
    /// </summary>
    [HttpPost("validate")]
    public IActionResult PostValidate([FromBody] SampleRequest request)
    {
        using var activity = Activity.Current?.Source.StartActivity("SampleController.PostValidate");
        
        if (request is null)
        {
            Log.ForContext("business.operation", "validate_request")
               .ForContext("business.outcome", "validation_error")
               .ForContext("validation.error_type", "null_request")
               .Warning("Validation failed: Request body is null");
               
            return BadRequest(new { error = "Request body is required" });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            Log.ForContext("business.operation", "validate_request")
               .ForContext("business.outcome", "validation_error")
               .ForContext("validation.error_type", "missing_name")
               .ForContext("validation.field", "name")
               .Warning("Validation failed: Name is required");
               
            return BadRequest(new { error = "Name is required" });
        }

        if (request.Age is < 0 or > 150)
        {
            Log.ForContext("business.operation", "validate_request")
               .ForContext("business.outcome", "validation_error")
               .ForContext("validation.error_type", "invalid_range")
               .ForContext("validation.field", "age")
               .ForContext("validation.provided_value", request.Age)
               .Warning("Validation failed: Age must be between 0 and 150, provided: {0}", request.Age);
               
            return BadRequest(new { error = "Age must be between 0 and 150" });
        }

        // Successful validation
        var responseData = new
        {
            Id = Guid.NewGuid(),
            Message = $"Hello, {request.Name}!",
            ProcessedAt = DateTimeOffset.UtcNow,
            ValidatedData = request
        };

        Log.ForContext("business.operation", "validate_request")
           .ForContext("business.outcome", "success")
           .ForContext("data.request", request, destructureObjects: true)
           .ForContext("data.response", responseData, destructureObjects: true)
           .Information("Request validation successful for user {0}, age {1}", request.Name, request.Age);

        return Ok(responseData);
    }

    /// <summary>
    /// Demonstrates timeout simulation
    /// </summary>
    [HttpGet("timeout")]
    public async Task<IActionResult> GetTimeoutAsync(CancellationToken cancellationToken = default)
    {
        using var activity = Activity.Current?.Source.StartActivity("SampleController.GetTimeout");
        
        try
        {
            Log.ForContext("business.operation", "timeout_simulation")
               .Information("Starting timeout simulation");

            // Simulate long-running operation that might timeout
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            
            return Ok(new { Message = "Operation completed without timeout" });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Log.ForContext("business.operation", "timeout_simulation")
               .ForContext("business.outcome", "timeout")
               .Warning("Operation was cancelled due to timeout");
               
            throw new TimeoutException("Operation timed out");
        }
    }

    private static async Task SimulateHeavyWorkAsync()
    {
        // Simulate CPU and I/O intensive work
        var tasks = new List<Task>();
        
        for (int i = 0; i < 5; i++)
        {
            tasks.Add(Task.Run(async () =>
            {
                // Simulate CPU work
                var result = 0;
                for (int j = 0; j < 1_000_000; j++)
                {
                    result += j;
                }
                
                // Simulate I/O work
                await Task.Delay(100);
                
                return result;
            }));
        }
        
        await Task.WhenAll(tasks);
    }
}

/// <summary>
/// Sample request model for validation demonstration
/// </summary>
public sealed record SampleRequest(string Name, int Age, string? Email = null);