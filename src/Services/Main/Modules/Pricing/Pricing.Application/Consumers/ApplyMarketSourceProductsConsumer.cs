using Application.Common.Extensions;
using Main.Modules.Product.Abstractions.Events;
using MassTransit;
using MediatR;
using Pricing.Application.Commands.Pricing;

namespace Pricing.Application.Consumers;

public class ApplyMarketSourceProductsConsumer(ISender sender) : IConsumer<MarketSourceProductsRequestedEvent>
{
	public async Task Consume(ConsumeContext<MarketSourceProductsRequestedEvent> context)
	{
		var source = context.Message.Source;
		var storageCode = context.Message.RequestedStorageCode;
		var products = context.Message.Products.Select(x => x.FromContract()).ToList();

		await sender.Send(
			new ApplyMarketSourceProductsCommand(
				context.Message.OccurredAt,
				source,
				storageCode,
				products),
			context.CancellationToken);
	}
}
