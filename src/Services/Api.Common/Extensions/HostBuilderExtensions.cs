using Api.Common.Logging;
using Api.Common.Models;
using Serilog;
using Serilog.Sinks.Loki;
using Serilog.Sinks.Loki.Labels;

namespace Api.Common.Extensions;

public static class HostBuilderExtensions
{
	private const int MaxDestructuredStringLength = 1000;
	private const int MaxDestructuredCollectionCount = 20;

	public static IHostBuilder AddLokiLogger(
		this IHostBuilder hostBuilder,
		IConfiguration configuration,
		string serviceName,
		string environment,
		IReadOnlyCollection<string>? ignoredRequestPaths = null)
	{
		var loggerConfiguration = GetLoggerConfiguration(
			configuration,
			serviceName,
			environment,
			configuration["LokiUrl"],
			ignoredRequestPaths);

		hostBuilder.UseSerilog(loggerConfiguration.CreateLogger());
		return hostBuilder;
	}

	public static IHostApplicationBuilder AddLokiLogger(
		this IHostApplicationBuilder builder,
		IConfiguration configuration,
		string serviceName,
		string environment,
		IReadOnlyCollection<string>? ignoredRequestPaths = null)
	{
		var logger = GetLoggerConfiguration(
				configuration,
				serviceName,
				environment,
				configuration["LokiUrl"],
				ignoredRequestPaths)
			.CreateLogger();
		builder.Logging.ClearProviders();
		builder.Logging.AddSerilog(logger, dispose: true);

		return builder;
	}

	private static LoggerConfiguration GetLoggerConfiguration(
		IConfiguration configuration,
		string serviceName,
		string environment,
		string? lokiUrl,
		IReadOnlyCollection<string>? ignoredRequestPaths)
	{
		var loggerConfiguration = new LoggerConfiguration()
			.ReadFrom
			.Configuration(configuration)
			.Enrich
			.FromLogContext()
			.Enrich
			.With<ActivityEnricher>()
			.Filter
			.With(new IgnoredRequestPathFilter(IgnoredRequestPaths.With(ignoredRequestPaths)))
			.Destructure
			.ToMaximumStringLength(MaxDestructuredStringLength)
			.Destructure
			.ToMaximumCollectionCount(MaxDestructuredCollectionCount);

		if (!string.IsNullOrWhiteSpace(lokiUrl))
			loggerConfiguration.WriteTo.LokiHttp(() => new LokiSinkConfiguration
			{
				LokiUrl = lokiUrl,
				LogLabelProvider = new CustomLogLabelProvider(
					[new LokiLabel("service", serviceName), new LokiLabel("env", environment)])
			});

		return loggerConfiguration;
	}
}
