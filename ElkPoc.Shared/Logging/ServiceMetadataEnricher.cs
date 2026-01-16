using ElkPoc.Shared.Configuration;
using Microsoft.Extensions.Options;
using Serilog.Core;
using Serilog.Events;

namespace ElkPoc.Shared.Logging;

public sealed class ServiceMetadataEnricher : ILogEventEnricher
{
    private readonly ServiceMetadata _serviceMetadata;

    public ServiceMetadataEnricher(IOptions<ServiceMetadata> serviceMetadata)
    {
        _serviceMetadata = serviceMetadata.Value;
    }

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("service.name", _serviceMetadata.Name));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("service.version", _serviceMetadata.Version));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("service.environment", _serviceMetadata.Environment));
    }
}
