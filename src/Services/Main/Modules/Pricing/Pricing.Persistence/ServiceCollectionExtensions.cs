using Main.Modules.Product.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Common;
using Persistence.Extensions;
using Pricing.Application.Interfaces.Persistence;
using Pricing.Entities.Offers;
using Pricing.Persistence.ProductMerging;
using Pricing.Persistence.Repositories;

namespace Pricing.Persistence;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddPricingPersistence(this IServiceCollection services)
	{
		services.AddDbContextModule<PricingDbContextModule>().AddEntities(typeof(PriceOffer).Assembly);

		services.AddScoped<IPriceOfferRepository, PriceOfferRepository>();
		services.AddScoped<IProductPriceOptionRepository, ProductPriceOptionRepository>();
		services.AddScoped<IPriceOfferRefreshStateRepository, PriceOfferRefreshStateRepository>();
		services.AddScoped<IPriceOfferDailyStatRepository, PriceOfferDailyStatRepository>();
		services.AddScoped<IProductMergeParticipant, PriceOfferMergeParticipant>();
		services.AddScoped<IProductMergeParticipant, PriceOfferDailyStatMergeParticipant>();
		services.AddScoped<IProductMergeParticipant, PriceCandidateRecalculationMergeParticipant>();

		return services;
	}
}
