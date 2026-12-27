using Locan.Core.Interfaces;
using Main.Modules.Product.Abstractions;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
using Pricing.Entities;
using Pricing.Entities.Offers;

namespace Pricing.Persistence.ProductMerging;

public sealed class PriceOfferMergeParticipant(UnifiedDbContext context) : IProductMergeParticipant
{
	public int Order => 70;

	public string SystemName => "priceOffers";

	public ILocalizableMessage NameLocalizationMessage => ProductMergeParticipantPriceOffersMessage.Instance;

	public Task<int> CountAsync(int sourceId, CancellationToken cancellationToken = default)
		=> context.Set<PriceOffer>().CountAsync(x => x.ProductId == sourceId, cancellationToken);

	public async Task MergeAsync(int sourceId, int targetId, CancellationToken cancellationToken = default)
	{
		var offers = context.Set<PriceOffer>();

		await offers
			.Where(x => x.ProductId == sourceId)
			.Where(x => !offers.Any(t =>
				t.ProductId == targetId &&
				t.Source == x.Source &&
				t.SourceOfferKey == x.SourceOfferKey &&
				t.OfferForStorage == x.OfferForStorage))
			.ExecuteUpdateAsync(s => s.SetProperty(x => x.ProductId, targetId), cancellationToken);

		await offers.Where(x => x.ProductId == sourceId).ExecuteDeleteAsync(cancellationToken);
	}
}
