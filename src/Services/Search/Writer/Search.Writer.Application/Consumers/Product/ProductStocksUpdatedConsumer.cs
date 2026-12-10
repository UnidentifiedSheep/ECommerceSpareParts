using Contracts.Storage;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductStocksUpdatedConsumer(IProductIndexWriter writer) : IConsumer<ProductStocksUpdatedEvent>
{
	public Task Consume(ConsumeContext<ProductStocksUpdatedEvent> context)
		=> writer.ApplyStockUpdates(
			context.Message.Items
				.Select(item => new ProductStockUpdate(
					item.ProductId,
					new Dictionary<string, int> { [context.Message.StorageCode] = item.Quantity },
					context.Message.OccurredAt,
					IsSnapshot: false))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductStocksUpdatedConsumerDefinition : ConsumerDefinition<ProductStocksUpdatedConsumer>
{
	public ProductStocksUpdatedConsumerDefinition() => ConcurrentMessageLimit = 1;
}
