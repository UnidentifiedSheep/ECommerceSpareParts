using MarketSources.Models;
using MarketSources.Sources;
using Pricing.Entities.Enums;

namespace Pricing.Application.Extensions;

public static class PriceOfferSourceExtensions
{
	public static PriceOfferSource ToSource(this MarketSourceKey supplier)
		=> supplier.Value switch
		{
			ArmtekMarketSource.Name => PriceOfferSource.Armtek,
			FavoritPartsMarketSource.Name => PriceOfferSource.FavoriteParts,
			TmtrMarketSource.Name => PriceOfferSource.Tmtr,
			_ => throw new ArgumentOutOfRangeException(
				nameof(supplier),
				supplier,
				null)
		};

	public static MarketSourceKey? ToSupplier(this PriceOfferSource source)
		=> source switch
		{
			PriceOfferSource.Armtek => ArmtekMarketSource.SourceKey,
			PriceOfferSource.FavoriteParts => FavoritPartsMarketSource.SourceKey,
			PriceOfferSource.Tmtr => TmtrMarketSource.SourceKey,
			_ => (MarketSourceKey?)null
		};

	public static PriceOfferSourceType GetSourceType(this PriceOfferSource source)
		=> source == PriceOfferSource.OurWarehouse
			? PriceOfferSourceType.OurWarehouse
			: PriceOfferSourceType.Supplier;
}
