using Api.Common.Logging;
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
		string environment)
	{
		var loggerConfiguration = GetLoggerConfiguration(
			configuration,
			serviceName,
			environment,
			configuration["LokiUrl"]);

		hostBuilder.UseSerilog(loggerConfiguration.CreateLogger());
		return hostBuilder;
	}

	public static IHostApplicationBuilder AddLokiLogger(
		this IHostApplicationBuilder builder,
		IConfiguration configuration,
		string serviceName,
		string environment)
	{
		var logger = GetLoggerConfiguration(
				configuration,
				serviceName,
				environment,
				configuration["LokiUrl"])
			.CreateLogger();
		builder.Logging.AddSerilog(logger);

		return builder;
	}

	private static LoggerConfiguration GetLoggerConfiguration(
		IConfiguration configuration,
		string serviceName,
		string environment,
		string? lokiUrl)
	{
		var loggerConfiguration = new LoggerConfiguration()
			.ReadFrom
			.Configuration(configuration)
			.Enrich
			.FromLogContext()
			.Enrich
			.With<ActivityEnricher>()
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
