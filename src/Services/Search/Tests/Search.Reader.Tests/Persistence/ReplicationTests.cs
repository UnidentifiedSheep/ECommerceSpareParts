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

	[Fact]
	public async Task Start_DeletesOlderVersionsAndTheirSessions()
	{
		var schema = _indexes.ProductSchema;
		var stale = $"{schema.IndexName}-v{schema.Version - 1}";
		var other = $"producers-v{schema.Version - 1}";
		var sessions = Path.Combine(_indexes.ReaderPath, ".sessions");
		Directory.CreateDirectory(Path.Combine(_indexes.ReaderPath, stale));
		Directory.CreateDirectory(Path.Combine(_indexes.ReaderPath, other));
		Directory.CreateDirectory(Path.Combine(sessions, stale));

		using var replica = _indexes.OpenReplica(schema, new Lucene.Net.Replicator.LocalReplicator());
		await replica.StartAsync(Token);
		await replica.StopAsync(Token);

		Directory.Exists(Path.Combine(_indexes.ReaderPath, stale)).Should().BeFalse();
		Directory.Exists(Path.Combine(sessions, stale)).Should().BeFalse();
		Directory.Exists(Path.Combine(_indexes.ReaderPath, other)).Should().BeTrue();
		Directory.Exists(Path.Combine(_indexes.ReaderPath, schema.VersionedName)).Should().BeTrue();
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
