using Main.Modules.Product.Abstractions.Events;
using Main.Modules.Product.Application.Commands.ProductEnrichment;
using Main.Modules.Product.Application.Consumers;
using MarketSources.Sources;
using MassTransit;
using MediatR;
using Moq;

namespace Tests.HandlersTests.ProductEnrichment;

public sealed class MarketSourceProductsRequestedConsumerTests
{
	[Theory]
	[InlineData("main", 1)]
	[InlineData(null, 0)]
	public async Task Consume_ImportsOnlySupplierProducts(string? storageCode, int imports)
	{
		var sender = new Mock<ISender>();
		var context = new Mock<ConsumeContext<MarketSourceProductsRequestedEvent>>();
		context.SetupGet(x => x.Message)
			.Returns(
				new MarketSourceProductsRequestedEvent
				{
					OccurredAt = DateTime.UtcNow,
					Source = ArmtekMarketSource.SourceKey,
					RequestedStorageCode = storageCode,
					Products = []
				});

		await new MarketSourceProductsRequestedConsumer(sender.Object).Consume(context.Object);

		sender.Verify(
			x => x.Send(It.IsAny<ImportSupplierProductCommand>(), It.IsAny<CancellationToken>()),
			Times.Exactly(imports));
	}
}
