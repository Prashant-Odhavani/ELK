using ElkPoc.Shared.Configuration;
using ElkPoc.Shared.Logging;
using ElkPoc.Shared.Middleware;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Sinks.Elasticsearch;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting Email Service application");

    var builder = WebApplication.CreateBuilder(args);

    builder.Services.Configure<ServiceMetadata>(
        builder.Configuration.GetSection(ServiceMetadata.SectionName));
    
    builder.Services.Configure<LoggingConfiguration>(
        builder.Configuration.GetSection(LoggingConfiguration.SectionName));

    builder.Services.AddSingleton<ServiceMetadataEnricher>();
    builder.Services.AddSingleton<TraceContextEnricher>();

    // Configure Serilog with Elasticsearch sink
    builder.Host.UseSerilog((context, services, configuration) =>
    {
        var loggingConfig = context.Configuration.GetSection(LoggingConfiguration.SectionName).Get<LoggingConfiguration>() 
            ?? new LoggingConfiguration();

        var elasticsearchOptions = new ElasticsearchSinkOptions(new Uri(loggingConfig.ElasticsearchUrl))
        {
            AutoRegisterTemplate = true,
            AutoRegisterTemplateVersion = AutoRegisterTemplateVersion.ESv7,
            IndexFormat = "dotnet-logs-{0:yyyy.MM.dd}",
            ModifyConnectionSettings = conn => conn.BasicAuthentication(
                loggingConfig.ElasticsearchUsername, 
                loggingConfig.ElasticsearchPassword)
                .ServerCertificateValidationCallback((o, cert, chain, errors) => true), // Accept self-signed certs
            EmitEventFailure = EmitEventFailureHandling.WriteToSelfLog,
            BatchPostingLimit = 50,
            Period = TimeSpan.FromSeconds(2),
            MinimumLogEventLevel = LogEventLevel.Verbose
        };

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
            .WriteTo.Elasticsearch(elasticsearchOptions);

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

    Log.Information("Email Service configured successfully");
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
