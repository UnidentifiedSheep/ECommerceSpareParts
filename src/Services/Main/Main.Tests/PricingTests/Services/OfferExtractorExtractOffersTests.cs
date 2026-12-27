using System.Net;
using Application.Common.Interfaces.Cache;
using FluentAssertions;
using Integrations.Common;
using Integrations.MarketSource.Interfaces;
using Integrations.MarketSource.Models;
using Integrations.MarketSource.Models.Requests;
using Main.Modules.Product.Abstractions;
using MarketSources.Enums;
using MarketSources.Models;
using MarketSources.Sources;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Models;
using Pricing.Application.Services.Pricing;
using Pricing.Entities.Enums;

namespace Tests.PricingTests.Services;

public sealed class OfferExtractorExtractOffersTests
{
	private const int ProductId = 7;
	private const string StorageCode = "main";

	private static readonly MarketSourceKey Armtek = ArmtekMarketSource.SourceKey;
	private static readonly MarketSourceKey Tmtr = TmtrMarketSource.SourceKey;
	private static readonly MarketSourceKey Favorit = FavoritPartsMarketSource.SourceKey;

	private readonly Mock<IOfferRequestMarkerService> _markers = new();
	private readonly Mock<IProductReferenceResolver> _references = new();

	private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

	public OfferExtractorExtractOffersTests() => Mark();

	[Fact]
	public async Task ExtractOffers_LoadsReferencesOnceForNotMarkedSources()
	{
		Mark(Favorit);
		SetupReferences();

		var result = await ExtractAsync(Client(Armtek), Client(Tmtr), Client(Favorit));

		_references.Verify(
			x => x.GetMarketSourceReferencesAsync(
				It.IsAny<IReadOnlyCollection<int>>(),
				It.Is<IReadOnlyCollection<MarketSourceKey>>(sources => sources.SequenceEqual(new[] { Armtek, Tmtr })),
				It.IsAny<CancellationToken>()),
			Times.Once);
		_references.VerifyNoOtherCalls();
		result.Select(x => (x.Source, x.Status))
			.Should()
			.Equal(
				(Armtek, OfferExtractionStatus.ReturnedEmpty),
				(Tmtr, OfferExtractionStatus.ReturnedEmpty),
				(Favorit, OfferExtractionResult.SkippedByRefreshMarker(Favorit).Status));
	}

	[Fact]
	public async Task ExtractOffers_AllSourcesMarked_DoesNotLoadReferences()
	{
		Mark(Armtek);

		await ExtractAsync(Client(Armtek));

		_references.VerifyNoOtherCalls();
	}

	[Fact]
	public async Task ExtractOffers_RequestsSourcesInParallelAndMarksEachWhenReady()
	{
		SetupReferences();
		var slow = new TaskCompletionSource<Response<IReadOnlyList<MarketSourceProduct>>>(
			TaskCreationOptions.RunContinuationsAsynchronously);
		var fastMarked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		_markers
			.Setup(x => x.MarkAsOkAsync(Tmtr, ProductId, StorageCode, It.IsAny<CancellationToken>()))
			.Callback(fastMarked.SetResult)
			.Returns(Task.CompletedTask);

		var extraction = ExtractAsync(Client(Armtek, () => slow.Task), Client(Tmtr));
		await fastMarked.Task.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken);

		extraction.IsCompleted.Should().BeFalse();
		slow.SetResult(Empty());
		(await extraction).Should().HaveCount(2);
	}

	[Fact]
	public async Task ExtractOffers_FailedSource_DoesNotAffectOthers()
	{
		SetupReferences();

		var result = await ExtractAsync(
			Client(Armtek, () => throw new HttpRequestException("failed", null, HttpStatusCode.BadGateway)),
			Client(Tmtr));

		result.Select(x => x.Status)
			.Should()
			.Equal(OfferExtractionResult.Failed(Armtek).Status, OfferExtractionStatus.ReturnedEmpty);
		_markers.Verify(x => x.MarkAsFailedAsync(Armtek, ProductId, StorageCode), Times.Once);
		_markers.Verify(
			x => x.MarkAsOkAsync(Tmtr, ProductId, StorageCode, It.IsAny<CancellationToken>()),
			Times.Once);
	}

	[Fact]
	public async Task ExtractOffers_UnknownProduct_ReturnsNoReference()
	{
		_references
			.Setup(x => x.GetMarketSourceReferencesAsync(
				It.IsAny<IReadOnlyCollection<int>>(),
				It.IsAny<IReadOnlyCollection<MarketSourceKey>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync([]);

		var result = await ExtractAsync(Client(Armtek));

		result.Should().ContainSingle().Which.Status.Should().Be(OfferExtractionStatus.NoReference);
		_markers.Verify(x => x.MarkAsFailedAsync(Armtek, ProductId, StorageCode), Times.Once);
	}

	private void Mark(params MarketSourceKey[] sources)
		=> _markers
			.Setup(x => x.GetMarkedSourcesAsync(
				It.IsAny<IReadOnlyCollection<MarketSourceKey>>(),
				ProductId,
				StorageCode,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(sources.ToHashSet());

	private void SetupReferences()
		=> _references
			.Setup(x => x.GetMarketSourceReferencesAsync(
				It.IsAny<IReadOnlyCollection<int>>(),
				It.IsAny<IReadOnlyCollection<MarketSourceKey>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync((
					IReadOnlyCollection<int> _,
					IReadOnlyCollection<MarketSourceKey> sources,
					CancellationToken _)
				=> sources
					.Select(x => new MarketSourceProductReference(ProductId, x, "SKU", "Brand", true))
					.ToList());

	private Task<OfferExtractionResult[]> ExtractAsync(params IMarketSourceClient[] clients)
	{
		var factory = new Mock<IMarketSourceClientFactory>();
		factory
			.Setup(x => x.GetAvailableClients(MarketSourceRoles.Supplier, It.IsAny<CancellationToken>()))
			.ReturnsAsync(clients.ToList());
		var locks = new Mock<IDistributedLockProvider>();
		locks
			.Setup(x => x.TryExecuteWithLock(
				It.IsAny<string>(),
				It.IsAny<TimeSpan>(),
				It.IsAny<Func<CancellationToken, Task<OfferExtractionResult>>>(),
				It.IsAny<CancellationToken>()))
			.Returns((
				string _,
				TimeSpan _,
				Func<CancellationToken, Task<OfferExtractionResult>> action,
				CancellationToken token) => action(token)!);

		return new OfferExtractorService(
			NullLogger<OfferExtractorService>.Instance,
			locks.Object,
			_references.Object,
			_markers.Object,
			factory.Object).ExtractOffers(
			MarketSourceRoles.Supplier,
			StorageCode,
			ProductId,
			CancellationToken);
	}

	private static IMarketSourceClient Client(
		MarketSourceKey source,
		Func<Task<Response<IReadOnlyList<MarketSourceProduct>>>>? response = null)
	{
		var client = new Mock<IMarketSourceClient>();
		client.SetupGet(x => x.Source).Returns(source);
		client
			.Setup(x => x.GetProductsAsync(It.IsAny<GetProductsRequest>(), It.IsAny<CancellationToken>()))
			.Returns(response ?? (() => Task.FromResult(Empty())));
		return client.Object;
	}

	private static Response<IReadOnlyList<MarketSourceProduct>> Empty()
		=> Response<IReadOnlyList<MarketSourceProduct>>.Ok([]);
}
