using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Services;
using Application.Common.LRT;
using Domain.CommonEntities.Job;
using FluentAssertions;
using MarketSources.Enums;
using MarketSources.Sources;
using Moq;
using Pricing.Application.Commands.Pricing;
using Pricing.Application.Interfaces.Pricing;
using Pricing.Application.Lrts.OffersRefresh;
using Pricing.Application.Models;
using Pricing.Application.Models.Jobs;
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

		var result = await new RefreshOffersHandler(
				extractor.Object,
				transaction,
				Mock.Of<IJobService>(),
				new OffersRefreshJobProvider()).Handle(
			new RefreshOffersCommand(7, "main"),
			requestCancellation.Token);

		result.CreatedOffers.Should().BeSameAs(offers);
		transaction.Calls.Should().Be(1);
		transaction.Settings.Should().NotBeNull();
	}

	[Theory]
	[InlineData(null, MarketSourceRoles.Competitor)]
	[InlineData("main", MarketSourceRoles.Supplier)]
	public async Task Handle_DeferredWithOutdatedData_EnqueuesJobWithoutRequestingSources(
		string? storageCode,
		MarketSourceRoles roles)
	{
		var extractor = new Mock<IOfferExtractorService>(MockBehavior.Strict);
		extractor
			.Setup(x => x.NeedsRefresh(roles, storageCode, 7, It.IsAny<CancellationToken>()))
			.ReturnsAsync(true);
		var enqueued = new List<Job>();

		var result = await DeferredHandler(extractor.Object, enqueued)
			.Handle(new RefreshOffersCommand(7, storageCode, true), CancellationToken.None);

		result.CreatedOffers.Should().BeEmpty();
		var job = enqueued.Should().ContainSingle().Subject;
		job.SystemName.Should().Be(OffersRefreshLrt.LrtName);
		job.NaturalKey.Should().Be($"{OffersRefreshLrt.LrtName}:7:{storageCode}");
		var state = LrtStateSerializer.DeserializeInput<OffersRefreshState>(job.State);
		state.ProductId.Should().Be(7);
		state.StorageCode.Should().Be(storageCode);
	}

	[Fact]
	public async Task Handle_DeferredWithFreshData_DoesNotEnqueueJob()
	{
		var extractor = new Mock<IOfferExtractorService>(MockBehavior.Strict);
		extractor
			.Setup(x => x.NeedsRefresh(MarketSourceRoles.Competitor, null, 7, It.IsAny<CancellationToken>()))
			.ReturnsAsync(false);
		var enqueued = new List<Job>();

		await DeferredHandler(extractor.Object, enqueued)
			.Handle(new RefreshOffersCommand(7, null, true), CancellationToken.None);

		enqueued.Should().BeEmpty();
	}

	private static RefreshOffersHandler DeferredHandler(IOfferExtractorService extractor, List<Job> enqueued)
	{
		var jobService = new Mock<IJobService>();
		jobService
			.Setup(x => x.TryEnqueueJobsAsync(It.IsAny<IEnumerable<Job>>(), It.IsAny<CancellationToken>()))
			.Callback((IEnumerable<Job> jobs, CancellationToken _) => enqueued.AddRange(jobs))
			.ReturnsAsync([]);

		return new RefreshOffersHandler(
			extractor,
			Mock.Of<IApplicationTransaction>(),
			jobService.Object,
			new OffersRefreshJobProvider());
	}
}
