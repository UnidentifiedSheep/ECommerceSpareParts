using FluentAssertions;
using Lucene.Net.Search;
using Search.Enums;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Reader.Tests.Persistence;

public sealed class ReplicationTests : IAsyncLifetime
{
	private readonly SearchIndexes _indexes = new();

	private static CancellationToken Token => TestContext.Current.CancellationToken;

	public ValueTask InitializeAsync() => _indexes.InitializeAsync();

	public ValueTask DisposeAsync() => _indexes.DisposeAsync();

	[Fact]
	public void Replica_IsReadyAfterTheInitialWriterRevision()
		=> _indexes.ProductReplica.IsReady.Should().BeTrue();

	[Fact]
	public async Task Writes_BecomeSearchableAfterTheNextReplication()
	{
		await _indexes.ProductWriter.ApplyUpdates([Product(1)], Token);
		Count().Should().Be(0);

		_indexes.Sync();

		Count().Should().Be(1);
	}

	[Fact]
	public async Task ReopenedReplica_ServesTheLocalCopyBeforeReplicating()
	{
		await _indexes.ProductWriter.ApplyUpdates([Product(1)], Token);
		_indexes.Sync();

		using var reopened = _indexes.OpenReplica(_indexes.ProductSchema, new Lucene.Net.Replicator.LocalReplicator());

		reopened.IsReady.Should().BeTrue();
		reopened.Search(searcher => searcher.Search(new MatchAllDocsQuery(), 10).TotalHits).Should().Be(1);
	}

	private int Count() => _indexes.ProductReplica.Search(searcher => searcher.Search(new MatchAllDocsQuery(), 10).TotalHits);

	private static ProductCoreUpdate Product(int id)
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
