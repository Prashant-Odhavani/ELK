namespace ElkPoc.Api.Configuration;

public sealed class LoggingConfiguration
{
    public const string SectionName = "Logging";
    
    public string LogstashUrl { get; set; } = "http://localhost:8080";
    public string MinimumLevel { get; set; } = "Information";
    public int PerformanceThresholdMs { get; set; } = 1000;
    public bool IncludeRequestBody { get; set; } = false;
    public bool IncludeResponseBody { get; set; } = false;
}