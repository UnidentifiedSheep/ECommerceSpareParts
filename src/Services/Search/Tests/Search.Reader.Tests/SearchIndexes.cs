using System.Diagnostics.Metrics;
using Lucene.Net.Replicator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Search.Abstractions.Options;
using Search.Entities;
using Search.Index;
using Search.Index.Schemas;
using Search.Reader.Application.Configs;
using Search.Reader.Application.Projections;
using Search.Reader.Application.Queries.Search.Catalogue;
using Search.Reader.Persistence.Catalogue;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Repositories;
using Search.Reader.Persistence.Telemetry;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Writers;

namespace Search.Reader.Tests;

public sealed class SearchIndexes : IAsyncLifetime
{
	private static readonly Lazy<bool> SortConfiguration = new(() =>
	{
		SortByConfig.Configure();
		return true;
	});

	private readonly string _root = Path.Combine(Path.GetTempPath(), $"search-reader-tests-{Guid.NewGuid():N}");
	private readonly List<Func<Task>> _cleanup = [];
	private readonly List<Action> _sync = [];
	private readonly ServiceProvider _services = new ServiceCollection().AddMetrics().BuildServiceProvider();

	public SearchIndexes()
	{
		ReaderTelemetry = new SearchReaderTelemetry(MeterFactory);
	}

	public IMeterFactory MeterFactory => _services.GetRequiredService<IMeterFactory>();

	internal SearchReaderTelemetry ReaderTelemetry { get; }

	public ProductIndexSchema ProductSchema { get; } = new();

	public CatalogueCandidateIndexSchema CandidateSchema { get; } = new();

	public ProducerIndexSchema ProducerSchema { get; } = new();

	public CharacteristicIndexSchema CharacteristicSchema { get; } = new();

	internal ProductIndexWriter ProductWriter { get; private set; } = null!;

	internal CatalogueCandidateIndexWriter CandidateWriter { get; private set; } = null!;

	internal ProducerIndexWriter ProducerWriter { get; private set; } = null!;

	internal CharacteristicIndexWriter CharacteristicWriter { get; private set; } = null!;

	internal CharacteristicNameRepository CharacteristicNames { get; private set; } = null!;

	internal ProductSearchRepository Products { get; private set; } = null!;

	internal CatalogueCandidateSearchRepository Candidates { get; private set; } = null!;

	internal ProducerSearchRepository Producers { get; private set; } = null!;

	internal ReplicaIndex<Product> ProductReplica { get; private set; } = null!;

	public SearchInCatalogueHandler CatalogueHandler
		=> new(
			Products,
			Candidates,
			new ProductDtoProjectionProvider(
				new ProductDimensionsDtoProjectionProvider(),
				new ProductWeightDtoProjectionProvider()),
			new CatalogueCandidateDtoProjectionProvider());

	public async ValueTask InitializeAsync()
	{
		_ = SortConfiguration.Value;
		var (productHost, productReplica) = await Start(ProductSchema);
		var (candidateHost, candidateReplica) = await Start(CandidateSchema);
		var (producerHost, producerReplica) = await Start(ProducerSchema);
		var (characteristicHost, characteristicReplica) = await Start(CharacteristicSchema);
		CharacteristicWriter = new CharacteristicIndexWriter(characteristicHost, CharacteristicSchema);
		CharacteristicNames = new CharacteristicNameRepository(characteristicReplica);
		ProductWriter = new ProductIndexWriter(productHost, ProductSchema);
		CandidateWriter = new CatalogueCandidateIndexWriter(candidateHost, CandidateSchema);
		ProducerWriter = new ProducerIndexWriter(producerHost, ProducerSchema);
		ProductReplica = productReplica;
		var highlighter = new Highlighter();
		Products = new ProductSearchRepository(
			productReplica,
			new ProductSearchRequestBuilder(ProductSchema),
			new ProductHighlighter(highlighter),
			ProductSchema);
		Candidates = new CatalogueCandidateSearchRepository(
			candidateReplica,
			new CatalogueCandidateSearchRequestBuilder(CandidateSchema),
			new CatalogueCandidateHighlighter(highlighter));
		Producers = new ProducerSearchRepository(producerReplica, new ProducerSearchRequestBuilder(ProducerSchema));
		Sync();
	}

	public void Sync()
	{
		foreach (var sync in _sync)
			sync();
	}

	internal string ReaderPath => Path.Combine(_root, "reader");

	internal ReplicaIndex<TEntity> OpenReplica<TEntity>(IndexSchema<TEntity> schema, IReplicator replicator)
		where TEntity : class
		=> new(
			schema,
			new FixedReplicatorFactory(replicator),
			Options.Create(new SearchReaderOptions
			{
				IndexPath = ReaderPath,
				WriterUrl = "http://unused",
				PollInterval = TimeSpan.FromHours(1)
			}),
			ReaderTelemetry,
			TimeProvider.System,
			NullLogger<ReplicaIndex<TEntity>>.Instance);

	public async ValueTask DisposeAsync()
	{
		for (var i = _cleanup.Count - 1; i >= 0; i--)
			await _cleanup[i]();
		ReaderTelemetry.Dispose();
		await _services.DisposeAsync();
		Directory.Delete(_root, recursive: true);
	}

	private async Task<(IndexHost<TEntity> Host, ReplicaIndex<TEntity> Replica)> Start<TEntity>(
		IndexSchema<TEntity> schema) where TEntity : class
	{
		var host = new IndexHost<TEntity>(
			schema,
			Options.Create(new SearchWriterOptions
			{
				IndexPath = Path.Combine(_root, "writer"),
				PublishInterval = TimeSpan.Zero
			}),
			TimeProvider.System,
			new PreviousVersionReindexer<TEntity>(schema, NullLogger<PreviousVersionReindexer<TEntity>>.Instance),
			NullLogger<IndexHost<TEntity>>.Instance);
		await host.StartAsync(CancellationToken.None);
		_cleanup.Add(async () =>
		{
			await host.StopAsync(CancellationToken.None);
			host.Dispose();
		});

		var replica = OpenReplica(schema, host.Replicator);
		await replica.StartAsync(CancellationToken.None);
		_cleanup.Add(async () =>
		{
			await replica.StopAsync(CancellationToken.None);
			replica.Dispose();
		});
		_sync.Add(replica.UpdateNow);
		return (host, replica);
	}

	private sealed class FixedReplicatorFactory(IReplicator replicator) : IWriterReplicatorFactory
	{
		public IReplicator Create(string indexName) => replicator;
	}
}
