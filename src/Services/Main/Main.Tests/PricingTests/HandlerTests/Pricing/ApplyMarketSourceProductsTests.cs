using FluentAssertions;
using Integrations.MarketSource.Models;
using Main.Modules.Product.Abstractions;
using MarketSources.Models;
using MarketSources.Sources;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Entities.Offers;

namespace Tests.PricingTests.HandlerTests.Pricing;

public sealed class ApplyMarketSourceProductsTests
{
	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	[Fact]
	public async Task Handle_UsesListContractAndSkipsUnresolvedProducts()
	{
		var handler = CreateHandler(
			Ok(
			[
				Resolved(
					"Brand A",
					"ABC-123",
					10),
				Resolved(
					"Brand B",
					"ABC-456",
					null)
			]),
			out var node,
			out var refresh);
		var position = new MarketSourcePosition { Id = "position" };

		await handler.Handle(
			Command(
			[
				Product(
					"Brand A",
					"ABC-123",
					[position]),
				Product("Brand B", "ABC-456")
			]),
			CancellationToken);

		var references =
			(IReadOnlyCollection<ProductReference>)node.Invocations
				.Should()
				.ContainSingle()
				.Which
				.Arguments[0];
		references.Select(reference => reference.ProducerName).Should().Equal("Brand A", "Brand B");
		references.Select(reference => reference.Sku).Should().Equal("ABC-123", "ABC-456");
		references.Should().OnlyContain(reference => reference.Source == ArmtekMarketSource.SourceKey);
		var positions = RefreshInput(refresh);
		positions.Keys.Should().Equal(10);
		positions[10].Should().Equal(position);
	}

	[Fact]
	public async Task Handle_AliasesResolvingToSameProduct_CombinePositionsWithoutDuplicateOffers()
	{
		var handler = CreateHandler(
			Ok(
			[
				Resolved(
					"Brand",
					"ABC-123",
					10),
				Resolved(
					"Brand alias",
					"ABC-123",
					10)
			]),
			out _,
			out var refresh);
		var first = new MarketSourcePosition { Id = "first" };
		var second = new MarketSourcePosition { Id = "second" };

		await handler.Handle(
			Command(
			[
				Product(
					"Brand",
					"ABC-123",
					[first]),
				Product(
					"Brand alias",
					"ABC-123",
					[first, second])
			]),
			CancellationToken);

		var positions = RefreshInput(refresh);
		positions.Keys.Should().Equal(10);
		positions[10].Should().Equal(first, second);
	}

	[Fact]
	public async Task Handle_IncludesAnaloguesInResolution()
	{
		var handler = CreateHandler(
			Ok(
			[
				Resolved(
					"Brand",
					"ABC-123",
					10),
				Resolved(
					"Analogue",
					"XYZ-123",
					20)
			]),
			out var node,
			out var refresh);
		var position = new MarketSourcePosition { Id = "analogue-position" };

		await handler.Handle(
			Command(
			[
				Product(
					"Brand",
					"ABC-123",
					analogues:
					[
						Product(
							"Analogue",
							"XYZ-123",
							[position])
					])
			]),
			CancellationToken);

		var references =
			(IReadOnlyCollection<ProductReference>)node.Invocations
				.Should()
				.ContainSingle()
				.Which
				.Arguments[0];
		references.Select(reference => reference.ProducerName).Should().Equal("Brand", "Analogue");
		RefreshInput(refresh)[20].Should().Equal(position);
	}

	[Fact]
	public async Task Handle_EmptyProducts_DoesNotResolveOrRefresh()
	{
		var handler = CreateHandler(
			Ok([]),
			out var node,
			out var refresh);

		await handler.Handle(Command([]), CancellationToken);

		node.VerifyNoOtherCalls();
		refresh.VerifyNoOtherCalls();
	}

	private static ApplyMarketSourceProductsHandler CreateHandler(
		IReadOnlyList<ResolvedProductReference> response,
		out Mock<IProductReferenceResolver> node,
		out Mock<IOfferRefreshService> refresh)
	{
		node = new Mock<IProductReferenceResolver>();
		node.Setup(client => client.ResolveAsync(
				It.IsAny<IReadOnlyCollection<ProductReference>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(response);
		refresh = new Mock<IOfferRefreshService>();
		refresh.Setup(service => service.RefreshOffersAsync(
				It.IsAny<DateTime>(),
				It.IsAny<string>(),
				It.IsAny<MarketSourceKey>(),
				It.IsAny<IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(Array.Empty<PriceOffer>());
		return new ApplyMarketSourceProductsHandler(refresh.Object, node.Object);
	}

	private static IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>>
		RefreshInput(Mock<IOfferRefreshService> refresh)
		=> (IReadOnlyDictionary<int, IReadOnlyList<MarketSourcePosition>>)refresh.Invocations
			.Should()
			.ContainSingle()
			.Which
			.Arguments[3];

	private static ApplyMarketSourceProductsCommand Command(IReadOnlyList<MarketSourceProduct> products)
		=> new(
			DateTime.UtcNow,
			ArmtekMarketSource.SourceKey,
			"main",
			products);

	private static MarketSourceProduct Product(
		string brand,
		string sku,
		IReadOnlyList<MarketSourcePosition>? positions = null,
		IReadOnlyList<MarketSourceProduct>? analogues = null)
		=> new()
		{
			Id = brand + sku, Brand = brand, Number = sku, Names = [], Positions = positions ?? [],
			Analogues = analogues ?? []
		};

	private static IReadOnlyList<ResolvedProductReference> Ok(IReadOnlyList<ResolvedProductReference> items)
		=> items;

	private static ResolvedProductReference Resolved(
		string brand,
		string sku,
		int? productId)
		=> new(
			productId.HasValue ? 1 : null,
			productId,
			sku,
			brand,
			ArmtekMarketSource.SourceKey);
}
