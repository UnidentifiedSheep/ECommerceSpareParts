using Application.Common.Interfaces.Persistence;
using FluentAssertions;
using MarketSources.Enums;
using MarketSources.Sources;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Entities.Offers;
using Tests.Stubs;

namespace Tests.PricingTests.HandlerTests.Pricing;

public sealed class RefreshOffersHandlerTests
{
	[Fact]
	public async Task Handle_RequestCancelledAfterExtraction_StillAppliesOffersInTransactionWithoutCancellation()
	{
		using var requestCancellation = new CancellationTokenSource();
		OfferExtractionResult[] extracted = [OfferExtractionResult.ReturnedEmpty(ArmtekMarketSource.SourceKey)];
		IReadOnlyList<PriceOffer> offers = [];
		var extractor = new Mock<IOfferExtractorService>();
		extractor.Setup(x => x.ExtractOffers(
				MarketSourceRoles.Supplier,
				"main",
				7,
				requestCancellation.Token))
			.ReturnsAsync(() =>
			{
				requestCancellation.Cancel();
				return extracted;
			});
		var refresh = new Mock<IOfferRefreshService>();
		refresh.Setup(x => x.ApplyExtractedOffersAsync(
				It.IsAny<DateTime>(),
				7,
				"main",
				extracted,
				It.Is<CancellationToken>(token => !token.CanBeCanceled)))
			.ReturnsAsync(offers);
		var context = new Mock<IApplicationTransactionContext>();
		context.Setup(x => x.GetRequiredService<IOfferRefreshService>()).Returns(refresh.Object);
		var transaction = new ApplicationTransactionStub(context.Object);

		var result = await new RefreshOffersHandler(extractor.Object, transaction).Handle(
			new RefreshOffersCommand(7, "main"),
			requestCancellation.Token);

		result.CreatedOffers.Should().BeSameAs(offers);
		transaction.Calls.Should().Be(1);
		transaction.Settings.Should().NotBeNull();
	}
}
