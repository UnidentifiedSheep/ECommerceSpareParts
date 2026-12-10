using Contracts.Products;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductWeightUpdatedConsumer(IProductIndexWriter writer) : IConsumer<ProductWeightUpdatedEvent>
{
	public Task Consume(ConsumeContext<ProductWeightUpdatedEvent> context)
		=> writer.ApplyUpdates(
			context.Message.Products
				.Select(ProductFieldUpdate (product) => ProductWeightUpdate.From(product, context.Message.UpdatedAt))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductWeightUpdatedConsumerDefinition : ConsumerDefinition<ProductWeightUpdatedConsumer>
{
	public ProductWeightUpdatedConsumerDefinition() => ConcurrentMessageLimit = 1;
}
