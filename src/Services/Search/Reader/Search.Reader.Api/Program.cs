using Abstractions;
using Api.Common;
using Api.Common.Extensions;
using Api.Common.Models.Options;
using Carter;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Search.Reader.Api.GraphQl;
using Search.Reader.Api.HealthChecks;
using Search.Reader.Application;
using Search.Reader.Persistence;
using Search.Reader.Persistence.Indexing;
using Search.Reader.Persistence.Telemetry;
using Security.Extensions;

const string serviceName = "Search";

var builder = WebApplication.CreateBuilder(args);
var env = builder.AddServiceConfiguration("search");

builder.Host.AddLokiLogger(builder.Configuration, "search.reader", env, ["/replicate"]);

builder.Services.AddHeaderSecretsOptions();
builder.Services.AddCommonApiInfrastructure(ServicesDefinitions.Search, "reader", ["/replicate"])
	.AddGraphQlServices(serviceName);
builder.Services
	.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter(SearchReaderTelemetry.Name))
	.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddSource(SearchReaderTelemetry.Name));
builder.Services.AddHealthChecks().AddCheck<ReplicaHealthCheck>("indexes");

builder
	.Services
	.AddEComAuth(builder.Configuration)
	.AddMinimalSecurityLayer()
	.AddReaderApplicationLayer(builder.Configuration)
	.AddReaderPersistenceLayer();

builder.Services.AddHttpClient(
	SearchWriterClient.Name,
	(provider, client) => client.DefaultRequestHeaders.Add(
		"X-Internal-Token",
		provider.GetRequiredService<IOptions<HeaderSecretOptions>>().Value.Key));

builder.Services.AddCarter(
	new DependencyContextAssemblyCatalog(typeof(Program).Assembly),
	c => c.WithEmptyValidators());

var app = builder.Build();

app.UseCommonApiPipeline();
app.MapGraphQL();

await app.RunWithGraphQLCommandsAsync(args);
