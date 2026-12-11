using System.Diagnostics;
using Application.Common.Models;
using FluentAssertions;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Search.Enums;
using Search.Reader.Application.Models.CatalogueSearch;
using Search.Reader.Persistence.Telemetry;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Telemetry;

public sealed class ReaderTelemetryTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Replication_RecordsDelayFromCommitTime()
	{
		await using var indexes = new SearchIndexes();
		await indexes.InitializeAsync();
		using var delay = new MetricCollector<double>(
			indexes.MeterFactory,
			SearchReaderTelemetry.Name,
			"search.reader.replication.delay");

		await indexes.ProductWriter.ApplyUpdates([Core(1)], Token);
		indexes.Sync();

		var measurement = delay.GetMeasurementSnapshot()
			.Should()
			.ContainSingle(value => Equals(value.Tags["index"], "products"))
			.Subject;
		measurement.Value.Should().BeInRange(0, 60);
	}

	[Fact]
	public async Task Search_CreatesQuerySpanPerIndex()
	{
		await using var indexes = new SearchIndexes();
		await indexes.InitializeAsync();
		await indexes.ProductWriter.ApplyUpdates([Core(1), Core(2)], Token);
		indexes.Sync();
		var stopped = new List<Activity>();
		using var listener = new ActivityListener
		{
			ShouldListenTo = source => source == indexes.ReaderTelemetry.ActivitySource,
			Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
			ActivityStopped = activity =>
			{
				lock (stopped) stopped.Add(activity);
			}
		};
		ActivitySource.AddActivityListener(listener);

		indexes.Products.Search(Criteria("product"));

		Activity[] activities;
		lock (stopped) activities = [.. stopped];
		var query = activities.Should().ContainSingle(activity => activity.OperationName == "search.query").Subject;
		query.GetTagItem("search.index").Should().Be("products");
		query.GetTagItem("search.total_hits").Should().Be(2L);
	}

	private static ProductSearchCriteria Criteria(string query)
		=> new()
		{
			Text = new CatalogueTextCriteria
			{
				Query = query,
				SkuModes = new HashSet<SearchMatchType>(),
				NameModes = new HashSet<SearchMatchType> { SearchMatchType.Contains }
			},
			Pagination = new Pagination(0, 20)
		};

	private static ProductCoreUpdate Core(int id)
		=> new()
		{
			ProductId = id,
			UpdatedAt = DateTime.UtcNow,
			Sku = $"SKU-{id}",
			NormalizedSku = $"sku{id}",
			Name = $"Product {id}",
			ProducerId = 1,
			ReadinessStatus = ProductReadinessStatus.Ready
		};
}
