using Serilog.Sinks.Loki;
using Serilog.Sinks.Loki.Labels;

namespace Api.Common.Logging;

public class CustomLogLabelProvider(IList<LokiLabel> lokiLabels) : ILogLabelProvider
{
	public IList<LokiLabel> GetLabels() => lokiLabels;

	public IList<string> PropertiesAsLabels { get; } = new List<string>
	{
		"level"
	};

	public IList<string> PropertiesToAppend { get; } = new List<string>
	{
		"TraceId", "SpanId"
	};

	public LokiFormatterStrategy FormatterStrategy
		=> LokiFormatterStrategy.SpecificPropertiesAsLabelsOrAppended;
}
