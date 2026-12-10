using Abstractions.Interfaces;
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

	private static readonly string[] DefaultUntracedPaths = ["/health", "/metrics"];

	internal static IServiceCollection AddCommonTelemetry(
		this IServiceCollection collection,
		IServiceDefinition serviceDefinition,
		string serviceNameSuffix,
		IReadOnlyCollection<string>? untracedPaths,
		bool isWebApi)
	{
		var ignoredPaths = DefaultUntracedPaths.Concat(untracedPaths ?? []).ToArray();
		collection
			.AddOpenTelemetry()
			.ConfigureResource(resource => resource
				.AddService(
					$"{serviceDefinition.ServiceName}.{serviceNameSuffix}",
					serviceInstanceId: Environment.MachineName)
				.AddAttributes([new KeyValuePair<string, object>("deployment.environment", GetEnvironmentName())]))
			.WithTracing(tracing =>
			{
				tracing
					.AddSource(CqrsDiagnostics.ActivitySourceName)
					.AddSource(MassTransitInstrumentation)
					.AddNpgsql()
					.AddHttpClientInstrumentation(options => options.FilterHttpRequestMessage = request
						=> !IsIgnoredPath(request.RequestUri?.AbsolutePath, ignoredPaths))
					.AddOtlpExporter();

				if (isWebApi)
					tracing.AddAspNetCoreInstrumentation(options => options.Filter = context
						=> !IsIgnoredPath(context.Request.Path.Value, ignoredPaths));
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

	private static bool IsIgnoredPath(string? path, IReadOnlyCollection<string> ignoredPaths)
		=> path is not null &&
			ignoredPaths.Any(ignored => path.StartsWith(ignored, StringComparison.OrdinalIgnoreCase));
}
