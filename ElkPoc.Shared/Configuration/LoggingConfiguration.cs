namespace ElkPoc.Shared.Configuration;

public sealed class LoggingConfiguration
{
    public const string SectionName = "Logging";
    
    public string LogstashUrl { get; set; } = "http://localhost:8080";
    public string ElasticsearchUrl { get; set; } = "http://localhost:9200";
    public string ElasticsearchUsername { get; set; } = "elastic";
    public string ElasticsearchPassword { get; set; } = "elastic123!";
    public string MinimumLevel { get; set; } = "Information";
    public int PerformanceThresholdMs { get; set; } = 1000;
    public bool IncludeRequestBody { get; set; } = false;
    public bool IncludeResponseBody { get; set; } = false;
    public string LogFilePath { get; set; } = "/logs";
}
