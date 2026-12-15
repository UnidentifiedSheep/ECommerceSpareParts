using Abstractions;
using Application.Common;
using Application.Common.Behaviors;
using Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NamedObject;
using NamedObject.Core.Interfaces;
using Search.Abstractions.Options;
using Search.Writer.Application.NamedObjects;

namespace Search.Writer.Application;

public static class ServiceProvider
{
	public static IServiceCollection AddWriterApplicationLayer(
		this IServiceCollection services,
		IConfiguration configuration)
	{
		services.AddOptions<DeletedProductsCleanupOptions>()
			.Bind(configuration.GetSection(DeletedProductsCleanupOptions.SectionName))
			.Validate(
				settings => settings.RetentionDays is >= 0 and <= 36500,
				"RetentionDays must be between 0 and 36500.")
			.ValidateOnStart();
		services.TryAddSingleton(TimeProvider.System);

		services.AddApplicationBase(
			ServicesDefinitions.Search,
			configuration,
			typeof(ServiceProvider).Assembly,
			typeof(ApplicationTransactionBehavior<,>),
			typeof(DbValidationBehavior<,>),
			typeof(CacheBehavior<,>));

		services.AddSingleton<INamedObjectGroupRegistry, NamedObjectGroupRegistry>();
		services.RegisterNamedObject<ILrtNamedObject>(typeof(ServiceProvider).Assembly);

		return services;
	}
}
