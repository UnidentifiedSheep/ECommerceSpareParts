using Contracts.Storage;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductStocksSnapshotConsumer(IProductIndexWriter writer) : IConsumer<ProductStocksSnapshotEvent>
{
	public Task Consume(ConsumeContext<ProductStocksSnapshotEvent> context)
		=> writer.ApplyStockUpdates(
			context.Message.Products
				.Select(product => new ProductStockUpdate(
					product.ProductId,
					product.Stocks,
					context.Message.OccurredAt,
					IsSnapshot: true))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductStocksSnapshotConsumerDefinition : ConsumerDefinition<ProductStocksSnapshotConsumer>
{
	public ProductStocksSnapshotConsumerDefinition() => ConcurrentMessageLimit = 1;
}
