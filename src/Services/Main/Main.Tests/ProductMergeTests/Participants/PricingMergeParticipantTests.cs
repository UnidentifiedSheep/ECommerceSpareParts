using Application.Common.LRT;
using Domain.CommonEntities.Job;
using FluentAssertions;
using MarketSources.Sources;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Lrts.PriceCandidateCalculation;
using Pricing.Entities.Offers;
using Pricing.Persistence.ProductMerging;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.ProductMergeTests.Participants;

public abstract class PricingMergeParticipantTestsBase<TParticipant> : ProductMergeParticipantTestsBase<TParticipant>
	where TParticipant : Main.Modules.Product.Abstractions.IProductMergeParticipant
{
	protected PricingMergeParticipantTestsBase(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	protected int CurrencyId => GetContext<CurrencyTestContext>().Currencies[0].Id;

	protected string[] StorageCodes
		=> GetContext<StorageTestContext>().Storages.Select(x => x.Code).Order().Take(2).ToArray();

	protected PriceOffer Offer(int productId, string storageCode, string sourceKey)
		=> PriceOffer.CreateForSupplier(
			productId,
			CurrencyId,
			storageCode,
			100,
			ArmtekMarketSource.SourceKey,
			sourceKey,
			5,
			1,
			1,
			0,
			3,
			3,
			90,
			DateTime.UtcNow.AddDays(1),
			DateTime.UtcNow.AddDays(2));

	protected PriceOffer CompetitorOffer(int productId, string sourceKey)
		=> PriceOffer.CreateForCompetitor(
			productId,
			CurrencyId,
			100,
			ArmtekMarketSource.SourceKey,
			sourceKey,
			"Warehouse",
			5,
			1,
			1,
			0,
			3,
			null,
			90,
			DateTime.UtcNow.AddDays(2));
}

public sealed class PriceOfferMergeParticipantTests(CombinedContainerFixture fixture)
	: PricingMergeParticipantTestsBase<PriceOfferMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesOffers_AndDropsDuplicatesByKey()
	{
		var storage = StorageCodes[0];
		var unique = Offer(SourceId, storage, "unique");
		var duplicate = Offer(SourceId, storage, "shared");
		var targetOffer = Offer(TargetId, storage, "shared");
		await AddAsync(unique, duplicate, targetOffer);

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<PriceOffer>())
			.Where(x => x.ProductId == SourceId || x.ProductId == TargetId)
			.Select(x => x.Id)
			.Should()
			.BeEquivalentTo([unique.Id, targetOffer.Id]);
		(await LoadAsync<PriceOffer>()).Single(x => x.Id == unique.Id).ProductId.Should().Be(TargetId);
	}

	[Fact]
	public async Task WithoutStorage_MovesOffers_AndDropsDuplicatesByKey()
	{
		var unique = CompetitorOffer(SourceId, "unique");
		var duplicate = CompetitorOffer(SourceId, "shared");
		var targetOffer = CompetitorOffer(TargetId, "shared");
		await AddAsync(unique, duplicate, targetOffer);

		await MergeAsync();

		(await LoadAsync<PriceOffer>())
			.Where(x => x.ProductId == TargetId)
			.Select(x => x.Id)
			.Should()
			.BeEquivalentTo([unique.Id, targetOffer.Id]);
	}
}

public sealed class PriceOfferDailyStatMergeParticipantTests(CombinedContainerFixture fixture)
	: PricingMergeParticipantTestsBase<PriceOfferDailyStatMergeParticipant>(fixture)
{
	[Fact]
	public async Task MovesStats_AndDropsDuplicatesByKey()
	{
		var storage = StorageCodes[0];
		var seenAt = new DateTime(2026, 11, 20, 10, 0, 0, DateTimeKind.Utc);
		await AddAsync(
			PriceOfferDailyStat.Create(SourceId, ArmtekMarketSource.SourceKey, storage, CurrencyId, 100, 1, seenAt),
			PriceOfferDailyStat.Create(SourceId, ArmtekMarketSource.SourceKey, storage, CurrencyId, 200, 2, seenAt),
			PriceOfferDailyStat.Create(TargetId, ArmtekMarketSource.SourceKey, storage, CurrencyId, 200, 7, seenAt));

		(await CountAsync()).Should().Be(2);
		await MergeAsync();

		(await LoadAsync<PriceOfferDailyStat>())
			.Where(x => x.ProductId == SourceId || x.ProductId == TargetId)
			.Select(x => (x.ProductId, x.PurchasePrice, x.OffersCount))
			.Should()
			.BeEquivalentTo([(TargetId, 100m, 1), (TargetId, 200m, 7)]);
	}
}

public sealed class PriceCandidateRecalculationMergeParticipantTests(CombinedContainerFixture fixture)
	: PricingMergeParticipantTestsBase<PriceCandidateRecalculationMergeParticipant>(fixture)
{
	[Fact]
	public async Task QueuesRecalculation_ForEveryTargetStorageWithOffers()
	{
		await AddAsync(
			Offer(TargetId, StorageCodes[0], "first"),
			Offer(TargetId, StorageCodes[1], "second"),
			CompetitorOffer(TargetId, "competitor"));

		await MergeAsync();

		var jobs = await Context.Set<Job>()
			.AsNoTracking()
			.Where(job => job.SystemName == PriceCandidateCalculationLrt.LrtName)
			.ToListAsync(CancellationToken);
		jobs.Select(job => LrtStateSerializer.DeserializeInput<PriceCandidateCalculationState>(job.State))
			.Select(state => (state.ProductId, state.StorageCode))
			.Should()
			.BeEquivalentTo([(TargetId, StorageCodes[0]), (TargetId, StorageCodes[1])]);
	}
}
