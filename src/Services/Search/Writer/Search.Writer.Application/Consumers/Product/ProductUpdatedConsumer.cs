using Contracts.Products;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductUpdatedConsumer(IProductIndexWriter writer) : IConsumer<ProductsUpdatedEvent>
{
	public Task Consume(ConsumeContext<ProductsUpdatedEvent> context)
		=> writer.ApplyUpdates(
			context.Message.Products
				.Select(ProductFieldUpdate (product) => ProductCoreUpdate.From(product, context.Message.UpdatedAt))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductUpdatedConsumerDefinition : ConsumerDefinition<ProductUpdatedConsumer>
{
	public ProductUpdatedConsumerDefinition() => ConcurrentMessageLimit = 8;
}
