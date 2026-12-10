using Common;

namespace Api.Common.Extensions;

public static class ServiceConfigurationExtensions
{
	public static string AddServiceConfiguration(
		this IHostApplicationBuilder builder,
		string serviceName,
		string configsPath = "/app/configs")
	{
		var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "";

		builder
			.Configuration
			.AddAppSettingsFromJsons(environment)
			.AddAppSettingsFromJsons(environment, configsPath)
			.AddConfigsFromJsons(
				"appsettings",
				"cfg",
				environment,
				configsPath)
			.AddConfigsFromJsons(
				serviceName,
				environment,
				configsPath)
			.AddConfigsFromJsons(
				serviceName,
				"cfg",
				environment,
				configsPath)
			.AddConfigsFromJsons(
				"appsettings",
				"secret",
				environment,
				configsPath)
			.AddConfigsFromJsons(
				serviceName,
				"secret",
				environment,
				configsPath);

		return environment;
	}
}
