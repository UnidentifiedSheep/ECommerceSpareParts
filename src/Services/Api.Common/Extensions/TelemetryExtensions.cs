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

	private static readonly string[] DefaultUntracedPaths = ["/health", "/metrics"];

	internal static IServiceCollection AddCommonTelemetry(
		this IServiceCollection collection,
		IServiceDefinition serviceDefinition,
		string serviceNameSuffix,
		IReadOnlyCollection<string>? untracedPaths,
		bool includeAspNetCoreInstrumentation = false,
		bool includePrometheusMetrics = false)
	{
		var ignoredPaths = DefaultUntracedPaths.Concat(untracedPaths ?? []).ToArray();
		var openTelemetry = collection
			.AddOpenTelemetry()
			.ConfigureResource(x => x.AddService($"{serviceDefinition.ServiceName}.{serviceNameSuffix}"))
			.WithTracing(tracing =>
			{
				tracing
					.AddSource(CqrsDiagnostics.ActivitySourceName)
					.AddSource(MassTransitInstrumentation)
					.AddNpgsql()
					.AddHttpClientInstrumentation(options => options.FilterHttpRequestMessage = request
						=> !IsIgnoredPath(request.RequestUri?.AbsolutePath, ignoredPaths))
					.AddOtlpExporter();

				if (includeAspNetCoreInstrumentation)
					tracing.AddAspNetCoreInstrumentation(options => options.Filter = context
						=> !IsIgnoredPath(context.Request.Path.Value, ignoredPaths));
			});

		if (includePrometheusMetrics)
			openTelemetry.WithMetrics(metrics =>
			{
				metrics
					.AddAspNetCoreInstrumentation()
					.AddProcessInstrumentation()
					.AddRuntimeInstrumentation()
					.AddPrometheusExporter();
				metrics.AddMeter(CqrsMetrics.MeterName, MassTransitInstrumentation);
			});

		return collection;
	}

	private static bool IsIgnoredPath(string? path, IReadOnlyCollection<string> ignoredPaths)
		=> path is not null &&
			ignoredPaths.Any(ignored => path.StartsWith(ignored, StringComparison.OrdinalIgnoreCase));
}
