using ElkPoc.Api.Configuration;
using ElkPoc.Api.Logging;
using ElkPoc.Api.Middleware;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using System.Diagnostics;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting ELK POC API application");

    var builder = WebApplication.CreateBuilder(args);

    builder.Services.Configure<ServiceMetadata>(
        builder.Configuration.GetSection(ServiceMetadata.SectionName));
    
    builder.Services.Configure<LoggingConfiguration>(
        builder.Configuration.GetSection(LoggingConfiguration.SectionName));

    builder.Services.AddSingleton<ServiceMetadataEnricher>();
    builder.Services.AddSingleton<TraceContextEnricher>();

    // Configure Serilog
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        var loggingConfig = context.Configuration.GetSection(LoggingConfiguration.SectionName).Get<LoggingConfiguration>();

        configuration
            .MinimumLevel.Is(Enum.Parse<LogEventLevel>(loggingConfig.MinimumLevel))
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithEnvironmentName()
            .Enrich.WithMachineName()
            .Enrich.WithProcessId()
            .Enrich.WithThreadId()
            .Enrich.With(services.GetRequiredService<ServiceMetadataEnricher>())
            .Enrich.With(services.GetRequiredService<TraceContextEnricher>())
            .WriteTo.Console(new CompactJsonFormatter())
            .WriteTo.Http(
                requestUri: loggingConfig.LogstashUrl,
                queueLimitBytes: null,
                textFormatter: new CompactJsonFormatter(),
                httpClient: null,
                period: TimeSpan.FromSeconds(2),
                restrictedToMinimumLevel: LogEventLevel.Verbose
            );

        // Conditional debug logging
        if (context.HostingEnvironment.IsDevelopment())
        {
            configuration.WriteTo.Debug();
        }
    });

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddHealthChecks();

    var app = builder.Build();

    app.UseMiddleware<GlobalExceptionMiddleware>();
    
    // Request correlation
    app.UseMiddleware<CorrelationIdMiddleware>();

    // Request/Response logging
    app.UseMiddleware<RequestResponseLoggingMiddleware>();

    // Serilog request logging
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers["User-Agent"].FirstOrDefault());
            diagnosticContext.Set("ClientIP", httpContext.Connection.RemoteIpAddress?.ToString());
        };
        options.GetLevel = (httpContext, elapsed, ex) => ex != null 
            ? LogEventLevel.Error 
            : elapsed > 1000 
                ? LogEventLevel.Warning 
                : LogEventLevel.Information;
    });

    // Health checks
    app.MapHealthChecks("/health");
    
    app.MapControllers();

    Log.Information("ELK POC API configured successfully");
    Log.Information("Service: {ServiceName} v{ServiceVersion} in {Environment}", 
        app.Configuration["ServiceMetadata:Name"], 
        app.Configuration["ServiceMetadata:Version"],
        app.Configuration["ServiceMetadata:Environment"]);

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
