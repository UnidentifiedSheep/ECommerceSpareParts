using Api.Common.Models;
using Serilog.Core;
using Serilog.Events;

namespace Api.Common.Logging;

internal sealed class IgnoredRequestPathFilter(IReadOnlyCollection<string> paths) : ILogEventFilter
{
	public bool IsEnabled(LogEvent logEvent)
		=> logEvent.Level >= LogEventLevel.Warning || !IgnoredRequestPaths.Contains(paths, GetPath(logEvent));

	private static string? GetPath(LogEvent logEvent)
	{
		if (logEvent.Properties.TryGetValue("RequestPath", out var requestPath) &&
			requestPath is ScalarValue { Value: string path })
			return path;

		return logEvent.Properties.TryGetValue("Uri", out var uri) &&
			uri is ScalarValue { Value: { } value } &&
			Uri.TryCreate(value.ToString(), UriKind.Absolute, out var parsed)
				? parsed.AbsolutePath
				: null;
	}
}
