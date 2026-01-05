namespace ElkPoc.Api.Configuration;

/// <summary>
/// Service metadata configuration for ECS-compliant logging
/// </summary>
public sealed class ServiceMetadata
{
    public const string SectionName = "ServiceMetadata";
    
    public string Name { get; set; } = "elk-poc-api";
    public string Version { get; set; } = "1.0.0";
    public string Environment { get; set; } = "Development";
}