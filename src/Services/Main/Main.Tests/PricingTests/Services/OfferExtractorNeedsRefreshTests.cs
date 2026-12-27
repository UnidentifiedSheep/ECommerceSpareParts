using Application.Common.Interfaces.Cache;
using FluentAssertions;
using Integrations.MarketSource.Interfaces;
using Main.Modules.Product.Abstractions;
using MarketSources.Enums;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Services.Pricing;

namespace Tests.PricingTests.Services;

public sealed class OfferExtractorNeedsRefreshTests
{
	[Theory]
	[InlineData(true, true, false)]
	[InlineData(true, false, true)]
	[InlineData(false, false, true)]
	public async Task NeedsRefresh_DependsOnMarkerOfEverySource(bool firstMarked, bool secondMarked, bool expected)
	{
		var service = Service(
			(ArmtekMarketSource.SourceKey, firstMarked),
			(TmtrMarketSource.SourceKey, secondMarked));

		(await service.NeedsRefresh(MarketSourceRoles.Supplier, "main", 7)).Should().Be(expected);
	}

	[Fact]
	public async Task NeedsRefresh_WithoutSources_ReturnsFalse()
		=> (await Service().NeedsRefresh(MarketSourceRoles.Supplier, "main", 7)).Should().BeFalse();

	private static OfferExtractorService Service(params (MarketSourceKey Source, bool Marked)[] sources)
	{
		var markers = new Mock<IOfferRequestMarkerService>();
		markers
			.Setup(x => x.GetMarkedSourcesAsync(
				It.IsAny<IReadOnlyCollection<MarketSourceKey>>(),
				7,
				"main",
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(sources.Where(x => x.Marked).Select(x => x.Source).ToHashSet());

		var factory = new Mock<IMarketSourceClientFactory>();
		factory
			.Setup(x => x.GetAvailableClients(MarketSourceRoles.Supplier, It.IsAny<CancellationToken>()))
			.ReturnsAsync(sources.Select(x => Mock.Of<IMarketSourceClient>(client => client.Source == x.Source)).ToList());

		return new OfferExtractorService(
			NullLogger<OfferExtractorService>.Instance,
			Mock.Of<IDistributedLockProvider>(),
			Mock.Of<IProductReferenceResolver>(),
			markers.Object,
			factory.Object);
	}
}
