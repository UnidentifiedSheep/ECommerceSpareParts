using Contracts.Products;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductDimensionsUpdatedConsumer(IProductIndexWriter writer) : IConsumer<ProductDimensionsUpdatedEvent>
{
	public Task Consume(ConsumeContext<ProductDimensionsUpdatedEvent> context)
		=> writer.ApplyUpdates(
			context.Message.Products
				.Select(ProductFieldUpdate (product) => ProductDimensionsUpdate.From(product, context.Message.UpdatedAt))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductDimensionsUpdatedConsumerDefinition : ConsumerDefinition<ProductDimensionsUpdatedConsumer>
{
	public ProductDimensionsUpdatedConsumerDefinition() => ConcurrentMessageLimit = 1;
}
