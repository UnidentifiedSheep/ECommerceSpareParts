using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Search.Reader.Persistence.Telemetry;

public sealed class SearchReaderTelemetry : IDisposable
{
	public const string Name = "Search.Reader";

	private static readonly InstrumentAdvice<double> DelayBuckets = new()
	{
		HistogramBucketBoundaries = [0.1, 0.25, 0.5, 1, 2, 5, 10, 30, 60, 120, 300, 600, 1800, 3600]
	};

	public SearchReaderTelemetry(IMeterFactory meterFactory)
	{
		var meter = meterFactory.Create(Name);
		ReplicationDelay = meter.CreateHistogram("search.reader.replication.delay", "s", null, null, DelayBuckets);
		ReplicationFailures = meter.CreateCounter<long>("search.reader.replication.failures", "{failure}");
	}

	public ActivitySource ActivitySource { get; } = new(Name);

	internal Histogram<double> ReplicationDelay { get; }

	internal Counter<long> ReplicationFailures { get; }

	public void Dispose() => ActivitySource.Dispose();
}
