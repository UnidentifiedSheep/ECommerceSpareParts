using Abstractions;
using Api.Common;
using Api.Common.Extensions;
using Api.Common.Middleware;
using Application.Common.Consumer;
using Contracts.Tasks;
using MassTransit;
using RabbitMq.Extensions;
using Search.Writer.Application;
using Search.Writer.Application.Consumers.CatalogueCandidate;
using Search.Writer.Application.Consumers.Characteristic;
using Search.Writer.Application.Consumers.Producer;
using Search.Writer.Application.Consumers.Product;
using Search.Writer.Host.HealthChecks;
using Search.Writer.Host.Replication;
using Search.Writer.Persistence;

var builder = WebApplication.CreateBuilder(args);
var env = builder.AddServiceConfiguration("search");

builder.AddLokiLogger(builder.Configuration, "search.writer", env, ["/replicate"]);

builder.Services.AddMessageBrokerOptions().AddHeaderSecretsOptions().AddRedisOptions();
builder.Services.AddCommonWorkerInfrastructure(ServicesDefinitions.Search, "writer", ["/replicate"]);
builder.Services.AddTransient<HeaderSecretMiddleware>();
builder.Services.AddHealthChecks().AddCheck<IndexHealthCheck>("indexes");
builder.Services.AddRedisHealthCheck();

builder.Services.AddMassTransit(x =>
{
	x.AddConsumer<ProducerUpdatedConsumer, ProducerUpdatedConsumerDefinition>();
	x.AddConsumer<ProducerDeletedConsumer, ProducerDeletedConsumerDefinition>();
	x.AddConsumer<CharacteristicUpdatedConsumer, CharacteristicUpdatedConsumerDefinition>();
	x.AddConsumer<CharacteristicDeletedConsumer, CharacteristicDeletedConsumerDefinition>();
	x.AddConsumer<ProductUpdatedConsumer, ProductUpdatedConsumerDefinition>();
	x.AddConsumer<ProductStocksUpdatedConsumer, ProductStocksUpdatedConsumerDefinition>();
	x.AddConsumer<ProductStocksSnapshotConsumer, ProductStocksSnapshotConsumerDefinition>();
	x.AddConsumer<ProductWeightUpdatedConsumer, ProductWeightUpdatedConsumerDefinition>();
	x.AddConsumer<ProductDimensionsUpdatedConsumer, ProductDimensionsUpdatedConsumerDefinition>();
	x.AddConsumer<ProductCharacteristicsUpdatedConsumer, ProductCharacteristicsUpdatedConsumerDefinition>();
	x.AddConsumer<CatalogueCandidateUpdatedConsumer, CatalogueCandidateUpdatedConsumerDefinition>();
	x.AddConsumer<CatalogueCandidateDeletedConsumer, CatalogueCandidateDeletedConsumerDefinition>();
	x.AddConsumer<ServiceTaskRequestedConsumer>();

	x.UsingRabbitMq((context, cfg) =>
	{
		cfg.ConfigureRabbitMq(context);

		cfg.ReceiveEndpoint(
			"search-tasks",
			ep =>
			{
				ep.ConfigureConsumeTopology = false;
				ep.ConcurrentMessageLimit = 1;
				ep.PrefetchCount = 1;
				ep.BindForService<ServiceTaskRequestedEvent>(ServicesDefinitions.Search);
				ep.ConfigureConsumer<ServiceTaskRequestedConsumer>(context);
			});

		cfg.ReceiveEndpoint(
			"search-queue",
			ep =>
			{
				ep.Durable = true;
				ep.PrefetchCount = 256;
				ep.ConfigureConsumer<ProductUpdatedConsumer>(context);
				ep.ConfigureConsumer<ProductStocksUpdatedConsumer>(context);
				ep.ConfigureConsumer<ProductStocksSnapshotConsumer>(context);
				ep.ConfigureConsumer<ProductWeightUpdatedConsumer>(context);
				ep.ConfigureConsumer<ProductDimensionsUpdatedConsumer>(context);
				ep.ConfigureConsumer<ProductCharacteristicsUpdatedConsumer>(context);
				ep.ConfigureConsumer<CatalogueCandidateUpdatedConsumer>(context);
				ep.ConfigureConsumer<CatalogueCandidateDeletedConsumer>(context);
				ep.ConfigureConsumer<ProducerUpdatedConsumer>(context);
				ep.ConfigureConsumer<ProducerDeletedConsumer>(context);
				ep.ConfigureConsumer<CharacteristicUpdatedConsumer>(context);
				ep.ConfigureConsumer<CharacteristicDeletedConsumer>(context);
			});
	});
});

builder
	.Services
	.AddWriterApplicationLayer(builder.Configuration)
	.AddWriterPersistenceLayer()
	.AddReplicationService();

var app = builder.Build();

app.UseMiddleware<HeaderSecretMiddleware>();
app.MapHealthChecks("/health");
app.MapReplication();

await app.RunAsync();
