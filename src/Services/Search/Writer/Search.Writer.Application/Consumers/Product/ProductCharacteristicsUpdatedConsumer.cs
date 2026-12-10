using Contracts.Products;
using MassTransit;
using Search.Writer.Application.Interfaces;
using Search.Writer.Application.Models.ProductUpdates;

namespace Search.Writer.Application.Consumers.Product;

public sealed class ProductCharacteristicsUpdatedConsumer(IProductIndexWriter writer) : IConsumer<ProductCharacteristicsUpdatedEvent>
{
	public Task Consume(ConsumeContext<ProductCharacteristicsUpdatedEvent> context)
		=> writer.ApplyUpdates(
			context.Message.Products
				.Select(ProductFieldUpdate (product) => ProductCharacteristicsUpdate.From(product, context.Message.UpdatedAt))
				.ToArray(),
			context.CancellationToken);
}

public sealed class ProductCharacteristicsUpdatedConsumerDefinition : ConsumerDefinition<ProductCharacteristicsUpdatedConsumer>
{
	public ProductCharacteristicsUpdatedConsumerDefinition() => ConcurrentMessageLimit = 8;
}
