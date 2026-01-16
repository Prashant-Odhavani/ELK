using Serilog.Core;
using Serilog.Events;
using System.Diagnostics;

namespace ElkPoc.Shared.Logging;

public sealed class TraceContextEnricher : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        var activity = Activity.Current;
        if (activity is not null)
        {
            if (activity.TraceId != default)
                logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("trace.id", activity.TraceId.ToString()));
            
            if (activity.SpanId != default)
                logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("span.id", activity.SpanId.ToString()));
        }
    }
}
