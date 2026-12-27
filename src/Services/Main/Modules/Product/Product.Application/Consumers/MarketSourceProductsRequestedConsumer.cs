using Main.Modules.Product.Abstractions.Events;
using Main.Modules.Product.Application.Commands.ProductEnrichment;
using MassTransit;
using MediatR;

namespace Main.Modules.Product.Application.Consumers;

public class MarketSourceProductsRequestedConsumer(ISender sender) : IConsumer<MarketSourceProductsRequestedEvent>
{
	public async Task Consume(ConsumeContext<MarketSourceProductsRequestedEvent> context)
	{
		if (context.Message.RequestedStorageCode is null)
			return;

		await sender.Send(
			new ImportSupplierProductCommand(context.Message.Source, context.Message.Products),
			context.CancellationToken);
	}
}
