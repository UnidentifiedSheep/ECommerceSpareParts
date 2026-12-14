using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Search.Abstractions.Options;
using Search.Entities;
using Search.Index;
using Search.Index.Schemas;
using Search.Reader.Application.Interfaces;
using Search.Reader.Persistence.Catalogue;
using Search.Reader.Persistence.Highlighting;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Interfaces;
using Search.Reader.Persistence.Repositories;
using Search.Reader.Persistence.Telemetry;

namespace Search.Reader.Persistence;

public static class ServiceProvider
{
	public static IServiceCollection AddReaderPersistenceLayer(this IServiceCollection services)
	{
		services.AddOptions<SearchReaderOptions>()
			.BindConfiguration(SearchReaderOptions.SectionName)
			.ValidateDataAnnotations()
			.ValidateOnStart();
		services.TryAddSingleton(TimeProvider.System);
		services.AddSingleton<SearchReaderTelemetry>();
		services.AddHttpClient(SearchWriterClient.Name);
		services.AddSingleton<IWriterReplicatorFactory, HttpWriterReplicatorFactory>();

		services.AddReplica<Product, ProductIndexSchema>();
		services.AddReplica<Producer, ProducerIndexSchema>();
		services.AddReplica<CatalogueCandidate, CatalogueCandidateIndexSchema>();
		services.AddReplica<Characteristic, CharacteristicIndexSchema>();

		services.AddSingleton<IHighlighter, Highlighter>();
		services.AddSingleton<IEntityHighlighter<Product>, ProductHighlighter>();
		services.AddSingleton<IEntityHighlighter<CatalogueCandidate>, CatalogueCandidateHighlighter>();

		services.AddSingleton<ProductSearchRequestBuilder>();
		services.AddSingleton<CatalogueCandidateSearchRequestBuilder>();
		services.AddSingleton<ProducerSearchRequestBuilder>();

		services.AddSingleton<IProductSearchRepository, ProductSearchRepository>();
		services.AddSingleton<ICatalogueCandidateSearchRepository, CatalogueCandidateSearchRepository>();
		services.AddSingleton<IProducerSearchRepository, ProducerSearchRepository>();
		services.AddSingleton<ICharacteristicNameRepository, CharacteristicNameRepository>();
		return services;
	}

	private static void AddReplica<TEntity, TSchema>(this IServiceCollection services)
		where TEntity : class
		where TSchema : IndexSchema<TEntity>, new()
	{
		services.AddSingleton<TSchema>();
		services.AddSingleton<IndexSchema<TEntity>>(provider => provider.GetRequiredService<TSchema>());
		services.AddSingleton<ReplicaIndex<TEntity>>();
		services.AddSingleton<IHostedService>(provider => provider.GetRequiredService<ReplicaIndex<TEntity>>());
		services.AddSingleton<IReplicaIndex>(provider => provider.GetRequiredService<ReplicaIndex<TEntity>>());
	}
}
