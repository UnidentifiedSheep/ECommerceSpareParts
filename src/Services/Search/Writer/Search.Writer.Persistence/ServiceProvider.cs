using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Search.Abstractions.Options;
using Search.Entities;
using Search.Index;
using Search.Index.Schemas;
using Search.Writer.Application.Interfaces;
using Search.Writer.Persistence.DocumentProviders;
using Search.Writer.Persistence.Indexing;
using Search.Writer.Persistence.Interfaces;
using Search.Writer.Persistence.Writers;

namespace Search.Writer.Persistence;

public static class ServiceProvider
{
	public static IServiceCollection AddWriterPersistenceLayer(this IServiceCollection services)
	{
		services.AddOptions<SearchWriterOptions>()
			.BindConfiguration(SearchWriterOptions.SectionName)
			.ValidateDataAnnotations()
			.ValidateOnStart();
		services.TryAddSingleton(TimeProvider.System);

		services.AddIndex<Product, ProductIndexSchema>();
		services.AddIndex<Producer, ProducerIndexSchema>();
		services.AddIndex<CatalogueCandidate, CatalogueCandidateIndexSchema>();
		services.AddIndex<Characteristic, CharacteristicIndexSchema>();

		services.AddSingleton<IProductIndexWriter, ProductIndexWriter>();
		services.AddSingleton<IProducerIndexWriter, ProducerIndexWriter>();
		services.AddSingleton<ICatalogueCandidateIndexWriter, CatalogueCandidateIndexWriter>();
		services.AddSingleton<ICharacteristicIndexWriter, CharacteristicIndexWriter>();
		services.AddSingleton<IProducerSearchDocumentProvider, MainProducerSearchDocumentProvider>();
		return services;
	}

	private static void AddIndex<TEntity, TSchema>(this IServiceCollection services)
		where TEntity : class
		where TSchema : IndexSchema<TEntity>, new()
	{
		services.AddSingleton<TSchema>();
		services.AddSingleton<IndexSchema<TEntity>>(provider => provider.GetRequiredService<TSchema>());
		services.AddSingleton<IIndexReindexer<TEntity>, PreviousVersionReindexer<TEntity>>();
		services.AddSingleton<IndexHost<TEntity>>();
		services.AddSingleton<IHostedService>(provider => provider.GetRequiredService<IndexHost<TEntity>>());
		services.AddSingleton<IReplicatedIndex>(provider => provider.GetRequiredService<IndexHost<TEntity>>());
	}
}
