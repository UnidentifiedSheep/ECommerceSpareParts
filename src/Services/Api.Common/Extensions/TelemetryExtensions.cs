using Abstractions.Interfaces;
using Api.Common.Models;
using Application.Common.Diagnostics;
using Application.Common.Models;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Api.Common.Extensions;

internal static class TelemetryExtensions
{
	private const string MassTransitInstrumentation = "MassTransit";
	private const int WorkerMetricsPort = 9464;

	internal static IServiceCollection AddCommonTelemetry(
		this IServiceCollection collection,
		IServiceDefinition serviceDefinition,
		string serviceNameSuffix,
		IReadOnlyCollection<string>? untracedPaths,
		bool isWebApi)
	{
		var ignoredPaths = IgnoredRequestPaths.With(untracedPaths);
		collection
			.AddOpenTelemetry()
			.ConfigureResource(resource => resource
				.AddService(
					$"{serviceDefinition.ServiceName}.{serviceNameSuffix}",
					serviceInstanceId: ServiceInstance.Id)
				.AddAttributes([new KeyValuePair<string, object>("deployment.environment", GetEnvironmentName())]))
			.WithTracing(tracing =>
			{
				tracing
					.AddSource(CqrsDiagnostics.ActivitySourceName)
					.AddSource(MassTransitInstrumentation)
					.AddNpgsql()
					.AddHttpClientInstrumentation(options => options.FilterHttpRequestMessage = request
						=> !IgnoredRequestPaths.Contains(ignoredPaths, request.RequestUri?.AbsolutePath))
					.AddOtlpExporter();

				if (isWebApi)
					tracing.AddAspNetCoreInstrumentation(options => options.Filter = context
						=> !IgnoredRequestPaths.Contains(ignoredPaths, context.Request.Path.Value));
			})
			.WithMetrics(metrics =>
			{
				metrics
					.AddProcessInstrumentation()
					.AddRuntimeInstrumentation()
					.AddHttpClientInstrumentation()
					.AddMeter(CqrsMetrics.MeterName, MassTransitInstrumentation);

				if (isWebApi)
					metrics.AddAspNetCoreInstrumentation().AddPrometheusExporter();
				else
					metrics.AddPrometheusHttpListener(options =>
					{
						options.Port = WorkerMetricsPort;
						options.ConfigureHttpListener = (_, listener) =>
						{
							listener.Prefixes.Clear();
							listener.Prefixes.Add($"http://*:{WorkerMetricsPort}/");
						};
					});
			});

		return collection;
	}

	private static string GetEnvironmentName()
		=> Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ??
			Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
}
