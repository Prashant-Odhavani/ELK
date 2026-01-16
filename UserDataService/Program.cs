using ElkPoc.Shared.Configuration;
using ElkPoc.Shared.Logging;
using ElkPoc.Shared.Middleware;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting User Data Service application");

    var builder = WebApplication.CreateBuilder(args);

    builder.Services.Configure<ServiceMetadata>(
        builder.Configuration.GetSection(ServiceMetadata.SectionName));
    
    builder.Services.Configure<LoggingConfiguration>(
        builder.Configuration.GetSection(LoggingConfiguration.SectionName));

    builder.Services.AddSingleton<ServiceMetadataEnricher>();
    builder.Services.AddSingleton<TraceContextEnricher>();

    // Configure Serilog with File sink for Filebeat
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        var loggingConfig = context.Configuration.GetSection(LoggingConfiguration.SectionName).Get<LoggingConfiguration>() 
            ?? new LoggingConfiguration();

        var logPath = loggingConfig.LogFilePath ?? "/logs";
        var logFile = Path.Combine(logPath, "userdata-service-.log");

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
            .WriteTo.File(
                formatter: new CompactJsonFormatter(),
                path: logFile,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                fileSizeLimitBytes: 100_000_000, // 100MB
                rollOnFileSizeLimit: true,
                shared: true,
                flushToDiskInterval: TimeSpan.FromSeconds(1)
            );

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
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<RequestResponseLoggingMiddleware>();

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

    app.MapHealthChecks("/health");
    app.MapControllers();

    Log.Information("User Data Service configured successfully");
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
