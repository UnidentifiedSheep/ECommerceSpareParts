using Application.Common.Attributes;
using Application.Common.Interfaces.Persistence;
using FluentAssertions;
using Main.Entities.Analytics;
using Main.Entities.Currency;
using Main.Entities.Sale.Sale;
using Main.Modules.Analytics.Application.Services;
using Main.Modules.Currency.Abstractions.Interfaces;
using Main.Modules.Sale.Application.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.DataBuilders.Sale;
using Tests.TestContainers.Combined;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Sale;

namespace Tests.DomainEventHandlers.Sale.SaleContentUpdate;

public class UpdateAnalyticsHandlerTests : IntegrationTest
{
	public UpdateAnalyticsHandlerTests(CombinedContainerFixture fixture) : base(fixture)
		=> RegisterBasicContext<SaleTestContext>();

	[Fact]
	public async Task FinancialChange_UpdatesAnalyticsUsingNearestHistoricalRate()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var rate = GetContext<CurrencyRatesTestContext>().Rates.First();
		var start = new DateTime(
			2020,
			1,
			1,
			0,
			0,
			0,
			DateTimeKind.Utc);
		await GetContext<CurrencyRatesTestContext>()
			.SetHistoryAsync(
				rate,
				[(start, 2m), (start.AddDays(10), 4m)],
				CancellationToken);
		var date = start.AddDays(8);
		await Execute(async () =>
		{
			sale.SetCurrency(rate.FromCurrencyId);
			sale.SetDateTime(date);
			var content = sale.Contents.Single();
			content.SetPriceAndDetails(
				120m,
				90m,
				content.Details.ToArray());
			await Context.SaveChangesAsync(CancellationToken);
		});
		var fact = await Context.Set<SaleContentAnalytics>()
			.AsNoTracking()
			.SingleAsync(item => item.SaleContentId == sale.Contents.Single().Id, CancellationToken);
		fact.OriginalAmountInBaseCurrency.Should().Be(30m * sale.Contents.Single().Count);
		fact.RevenueInBaseCurrency.Should().Be(22.5m * sale.Contents.Single().Count);
		(await Context.Set<SaleContentAnalytics>().CountAsync(CancellationToken)).Should().Be(1);
	}

	[Fact]
	public async Task CommentChange_PreservesAnalytics()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var before = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		await Execute(async () =>
		{
			sale.SetComment("changed");
			await Context.SaveChangesAsync(CancellationToken);
		});
		(await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken)).Should()
			.BeEquivalentTo(before);
	}

	[Fact]
	public async Task SoftDelete_KeepsAmountsAndDeactivatesAnalytics()
	{
		var before = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		await Execute(async () =>
		{
			GetContext<SaleTestContext>().Sale.Delete();
			await Context.SaveChangesAsync(CancellationToken);
		});
		var after = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		after.IsCompleted.Should().BeFalse();
		after.Should().BeEquivalentTo(before, options => options.Excluding(item => item.IsCompleted));
	}

	[Fact]
	public async Task MissingHistoricalRate_RollsBackSaleAndAnalytics()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var originalCurrency = sale.CurrencyId;
		var rate = GetContext<CurrencyRatesTestContext>().Rates.First();
		await GetContext<CurrencyRatesTestContext>()
			.SetHistoryAsync(
				rate,
				[],
				CancellationToken);
		await Scope.ServiceProvider
			.GetRequiredService<ICurrencyRateSnapshotProvider>()
			.Reload(CancellationToken);
		var before = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		await Assert.ThrowsAsync<CurrencyRateNotFoundException>(() => Execute(async () =>
		{
			sale.SetCurrency(rate.FromCurrencyId);
			sale.SetDateTime(
				new DateTime(
					1990,
					1,
					1,
					0,
					0,
					0,
					DateTimeKind.Utc));
			await Context.SaveChangesAsync(CancellationToken);
		}));
		(await Context.Set<Main.Entities.Sale.Sale.Sale>()
				.AsNoTracking()
				.SingleAsync(item => item.Id == sale.Id, CancellationToken)).CurrencyId
			.Should()
			.Be(originalCurrency);
		(await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken)).Should()
			.BeEquivalentTo(before);
	}

	[Fact]
	public async Task FinancialChange_UpdatesOnlyAffectedContentAndPreservesOtherSales()
	{
		var context = GetContext<SaleTestContext>();
		var second = NewContent();
		context.Sale.AddContent(second);
		var other = new SaleBuilder(Faker).WithUserId(context.Buyer.Id)
			.WithOrganizationId(context.Buyer.Id)
			.WithCurrencyId(context.Sale.CurrencyId)
			.WithStorageCode(context.Sale.StorageCode)
			.WithTransactionId(context.Transaction.Id)
			.WithContents([NewContent()])
			.Completed()
			.Build();
		await Context.AddAsync(other, CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();
		var secondFact = Fact(
			second,
			1m,
			1m,
			1m);
		var otherFact = Fact(
			other.Contents.Single(),
			2m,
			2m,
			2m);
		await Context.AddRangeAsync([secondFact, otherFact], CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();

		var content = context.Sale.Contents.First();
		await Execute(async () =>
		{
			content.SetPriceAndDetails(
				150m,
				100m,
				content.Details.ToArray());
			await Context.SaveChangesAsync(CancellationToken);
		});
		// Repeated changes update the same tracked analytics instance.
		await Execute(async () =>
		{
			content.SetPriceAndDetails(
				160m,
				110m,
				content.Details.ToArray());
			await Context.SaveChangesAsync(CancellationToken);
		});

		var facts = await Context.Set<SaleContentAnalytics>()
			.AsNoTracking()
			.ToDictionaryAsync(item => item.SaleContentId, CancellationToken);
		facts.Should().HaveCount(3);
		facts[content.Id].RevenueInBaseCurrency.Should().Be(110m * content.Count);
		facts[second.Id].RevenueInBaseCurrency.Should().Be(1m);
		facts[otherFact.SaleContentId].RevenueInBaseCurrency.Should().Be(2m);
	}

	[Fact]
	public async Task ContentCommentChange_DoesNotRebuildAnalytics()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var fact = await Context.Set<SaleContentAnalytics>().SingleAsync(CancellationToken);
		fact.Update(
			sale.Id,
			sale.OrganizationId,
			sale.UserId,
			sale.SaleDatetime,
			sale.Contents.Single().Count,
			1m,
			1m,
			1m);
		await Context.SaveChangesAsync(CancellationToken);

		await Execute(async () =>
		{
			sale.Contents.Single().SetComment("comment only");
			await Context.SaveChangesAsync(CancellationToken);
		});

		(await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken))
			.RevenueInBaseCurrency
			.Should()
			.Be(1m);
	}

	[Fact]
	public async Task AddingContent_CreatesAnalyticsForNewContent()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var content = NewContent();
		await Execute(async () =>
		{
			sale.AddContent(content);
			await Context.SaveChangesAsync(CancellationToken);
		});

		var facts = await Context.Set<SaleContentAnalytics>()
			.AsNoTracking()
			.ToDictionaryAsync(item => item.SaleContentId, CancellationToken);
		facts.Keys.Should().BeEquivalentTo(sale.Contents.Select(item => item.Id));
		facts[content.Id].RevenueInBaseCurrency.Should().Be(content.TotalSum);
	}

	[Fact]
	public async Task RemovingContent_CascadesAnalyticsDeletionAndPreservesRemainingContents()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var remaining = NewContent();
		sale.AddContent(remaining);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();
		await Context.AddAsync(
			Fact(
				remaining,
				1m,
				1m,
				1m),
			CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		DiscardPendingDomainEvents();
		var removed = sale.Contents.First();

		await Execute(async () =>
		{
			sale.RemoveContent(removed);
			Context.Remove(removed);
			await Context.SaveChangesAsync(CancellationToken);
		});

		var fact = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		fact.SaleContentId.Should().Be(remaining.Id);
		fact.RevenueInBaseCurrency.Should().Be(1m);
	}

	[Fact]
	public async Task FailureAfterUpdate_RollsBackAnalyticsChanges()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var before = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		await Assert.ThrowsAsync<InvalidOperationException>(() => Execute(async () =>
		{
			var content = sale.Contents.Single();
			content.SetPriceAndDetails(
				150m,
				100m,
				content.Details.ToArray());
			await Context.SaveChangesAsync(CancellationToken);
			await Scope.ServiceProvider
				.GetRequiredService<SaleAnalyticsWriter>()
				.WriteAsync(sale.Contents.Select(SaleContentSnapshots.From).ToArray(), CancellationToken);
			await Context.SaveChangesAsync(CancellationToken);
			throw new InvalidOperationException("Abort after updating analytics.");
		}));

		(await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken)).Should()
			.BeEquivalentTo(before);
	}

	[Fact]
	public async Task SaleDateChange_UpdatesAnalyticsForAllContents()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var second = NewContent();
		sale.AddContent(second);
		await Context.SaveChangesAsync(CancellationToken);
		await Context.AddAsync(
			Fact(
				second,
				1m,
				1m,
				1m),
			CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);

		await Execute(async () =>
		{
			sale.SetDateTime(sale.SaleDatetime.AddDays(-1));
			await Context.SaveChangesAsync(CancellationToken);
		});

		var facts = await Context.Set<SaleContentAnalytics>()
			.AsNoTracking()
			.ToDictionaryAsync(item => item.SaleContentId, CancellationToken);
		foreach (var content in sale.Contents)
			facts[content.Id].RevenueInBaseCurrency.Should().Be(content.TotalSum);
	}

	[Fact]
	public async Task FinancialChangeFollowedByContentRemoval_DoesNotRecreateDeletedAnalytics()
	{
		var sale = GetContext<SaleTestContext>().Sale;
		var removed = sale.Contents.Single();
		var remaining = NewContent();
		sale.AddContent(remaining);
		await Context.SaveChangesAsync(CancellationToken);
		await Context.AddAsync(
			Fact(
				remaining,
				1m,
				1m,
				1m),
			CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);

		await Execute(async () =>
		{
			sale.SetDateTime(sale.SaleDatetime.AddDays(-1));
			sale.RemoveContent(removed);
			Context.Remove(removed);
			await Context.SaveChangesAsync(CancellationToken);
		});

		var fact = await Context.Set<SaleContentAnalytics>().AsNoTracking().SingleAsync(CancellationToken);
		fact.SaleContentId.Should().Be(remaining.Id);
		fact.RevenueInBaseCurrency.Should().Be(remaining.TotalSum);
	}

	private static SaleContentAnalytics Fact(
		SaleContent content,
		decimal original,
		decimal revenue,
		decimal cost)
		=> SaleContentAnalytics.Create(
			content.Id,
			content.SaleId,
			content.Sale.OrganizationId,
			content.Sale.UserId,
			content.Sale.SaleDatetime,
			content.Count,
			original,
			revenue,
			cost);

	private SaleContent NewContent()
	{
		var context = GetContext<SaleTestContext>();
		var detail = new SaleContentDetailBuilder(Faker).WithCount(1)
			.WithPurchasePrice(40m)
			.WithCurrencyId(context.Sale.CurrencyId)
			.WithStorageContentIds([context.StorageContent.Id])
			.Build();
		return new SaleContentBuilder(Faker).WithProductId(context.Product.Id)
			.WithPrices(120m, 90m)
			.WithDetails([detail])
			.Build();
	}

	private Task Execute(Func<Task> action)
		=> Scope.ServiceProvider
			.GetRequiredService<IApplicationTransaction>()
			.WithSettings(TransactionalAttribute.ReadCommitted(0, 0))
			.ExecuteAsync(async (_, _) => await action(), CancellationToken);
}
