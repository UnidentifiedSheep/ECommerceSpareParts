using FluentAssertions;
using MarketSources.Sources;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.Interfaces.Pricing;
using Tests.TestContainers.Combined;

namespace Tests.PricingTests.Services;

public sealed class OfferRequestMarkerServiceTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	private const int ProductId = 7;

	private IOfferRequestMarkerService Markers
		=> Scope.ServiceProvider.GetRequiredService<IOfferRequestMarkerService>();

	[Theory]
	[InlineData("main")]
	[InlineData(null)]
	public async Task GetMarkedSources_ReturnsOkAndFailedSourcesOnly(string? storageCode)
	{
		await Markers.MarkAsOkAsync(ArmtekMarketSource.SourceKey, ProductId, storageCode, CancellationToken);
		await Markers.MarkAsFailedAsync(TmtrMarketSource.SourceKey, ProductId, storageCode);
		await Markers.MarkAsOkAsync(FavoritPartsMarketSource.SourceKey, ProductId, "other", CancellationToken);

		var marked = await Markers.GetMarkedSourcesAsync(
			[ArmtekMarketSource.SourceKey, TmtrMarketSource.SourceKey, FavoritPartsMarketSource.SourceKey],
			ProductId,
			storageCode,
			CancellationToken);

		marked.Should().BeEquivalentTo([ArmtekMarketSource.SourceKey, TmtrMarketSource.SourceKey]);
	}

	[Fact]
	public async Task GetMarkedSources_WithoutSources_ReturnsEmpty()
		=> (await Markers.GetMarkedSourcesAsync([], ProductId, "main", CancellationToken)).Should().BeEmpty();
}
