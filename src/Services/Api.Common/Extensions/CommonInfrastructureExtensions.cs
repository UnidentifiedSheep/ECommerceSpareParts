using System.Globalization;
using Abstractions.Interfaces;
using Abstractions.Models.Options;
using Api.Common.Middleware;
using Api.Common.OperationFilters;
using Locan.AspNetCore;

namespace Api.Common.Extensions;

public static class CommonInfrastructureExtensions
{
	public static IServiceCollection AddCommonApiInfrastructure(
		this IServiceCollection services,
		IServiceDefinition serviceDefinition,
		string serviceNameSuffix = "api",
		IReadOnlyCollection<string>? untracedPaths = null)
	{
		services.AddProjectJsonSerialization();
		services.AddOpenApi();
		services.AddEndpointsApiExplorer();
		services.AddSwaggerGen(c => c.OperationFilter<PermissionsOperationFilter>());
		services.ConfigureHttpJsonOptions(options =>
		{
			ProjectJsonOptions.Configure(options.SerializerOptions);
		});
		services.AddHttpContextAccessor();
		services.AddBaseExceptionHandlers();
		services.AddHealthChecks();
		services.AddConfiguredCors();
		services.AddCommonTelemetry(
			serviceDefinition,
			serviceNameSuffix,
			untracedPaths,
			isWebApi: true);

		services.AddTransient<HeaderSecretMiddleware>();

		services.AddLocanAspNetCore(options =>
		{
			options.DefaultCulture = "en";
			options.SupportedCultures = ["en", "ru", "tr"];
		});

		return services;
	}

	public static IServiceCollection AddCommonWorkerInfrastructure(
		this IServiceCollection services,
		IServiceDefinition serviceDefinition,
		string serviceNameSuffix = "worker",
		IReadOnlyCollection<string>? untracedPaths = null)
	{
		var defaultCulture = CultureInfo.GetCultureInfo("en");
		CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;
		CultureInfo.CurrentUICulture = defaultCulture;

		services.AddProjectJsonSerialization();
		services.AddCommonTelemetry(serviceDefinition, serviceNameSuffix, untracedPaths, isWebApi: false);

		services.AddLocanAspNetCore(options =>
		{
			options.DefaultCulture = defaultCulture.Name;
			options.SupportedCultures = ["en", "ru", "tr"];
		});

		return services;
	}
}
