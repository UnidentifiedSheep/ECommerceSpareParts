using Application.Common.Abstractions;
using Application.Common.Services.Events;
using Main.Entities.Logistics.Statistics;
using Main.Modules.Logistics.Application.Interfaces.Persistence;
using Pricing.Abstractions.Events;

namespace Main.Modules.Logistics.Application.DomainEventHandlers.OffersRefreshed;

public sealed class TrackDeliveryDailyStatsHandler(IDeliveryDailyStatRepository repository)
	: BatchableDomainEventHandler<OffersRefreshedEvent>
{
	public override async Task Handle(
		Batch<OffersRefreshedEvent> notification,
		CancellationToken cancellationToken)
	{
		var stats = notification.Items
			.Where(refreshed => refreshed.StorageCode != null)
			.SelectMany(refreshed => refreshed.Offers.Select(x => DeliveryDailyStat.Create(
				refreshed.Source,
				refreshed.StorageCode!,
				x.ProductId,
				x.DeliveryDays,
				x.DeliveryProbability,
				x.GuaranteedDeliveryDays,
				refreshed.SeenAt)))
			.GroupBy(x => x.GetId())
			.Select(group => group.Aggregate(DeliveryDailyStat.Merge))
			.ToList();

		await repository.UpsertAsync(stats, cancellationToken);
	}
}
