using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace Api.Common.Logging;

internal sealed class ActivityEnricher : ILogEventEnricher
{
	public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
	{
		if (Activity.Current is not { } activity) return;
		logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("TraceId", activity.TraceId.ToHexString()));
		logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("SpanId", activity.SpanId.ToHexString()));
	}
}
