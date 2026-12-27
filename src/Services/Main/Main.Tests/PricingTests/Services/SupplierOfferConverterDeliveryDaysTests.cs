using FluentAssertions;
using Integrations.MarketSource.Models;
using Main.Entities.Logistics.Enums;
using Main.Modules.Logistics.Application.Interfaces;
using MarketSources.Sources;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.Interfaces.Pricing;
using Tests.DataBuilders.Logistics;
using Tests.Extensions;
using Tests.TestContainers.Combined;
using Tests.TestContexts;
using Tests.TestContexts.Currency;
using Tests.TestContexts.Storage;

namespace Tests.PricingTests.Services;

public sealed class SupplierOfferConverterDeliveryDaysTests : IntegrationTest
{
	public SupplierOfferConverterDeliveryDaysTests(CombinedContainerFixture fixture) : base(fixture)
	{
		RegisterBasicContext<ProductTestContext>();
		RegisterBasicContext<CurrencyTestContext>();
		RegisterBasicContext<StorageTestContext>();
	}

	private int ProductId => GetContext<ProductTestContext>().Products[0].Id;

	private string StorageCode => GetContext<StorageTestContext>().Storages.First().Code;

	private string CurrencyCode => GetContext<CurrencyTestContext>().Currencies[0].Code;

	[Fact]
	public async Task Convert_StoresReceivingDaysInsteadOfDates()
	{
		await new DeliveryScheduleBuilder(Faker)
			.WithSupplier(ArmtekMarketSource.SourceKey)
			.WithStorageCode(StorageCode)
			.WithDays(DeliveryDays.All)
			.BuildAndAddToDb(Context, CancellationToken);
		await Scope.ServiceProvider.GetRequiredService<IDeliveryScheduleCacheRepository>()
			.InvalidateAsync(ArmtekMarketSource.SourceKey, StorageCode, CancellationToken);
		var now = DateTime.UtcNow;

		var result = await Scope.ServiceProvider.GetRequiredService<ISupplierOfferConverterService>().ConvertAsync(
			ProductId,
			StorageCode,
			ArmtekMarketSource.SourceKey,
			[Position("fast", now.AddDays(3), now.AddDays(5)), Position("past", now.AddDays(-2), now)],
			CancellationToken);

		var offers = result.Offers.ToDictionary(x => x.SourceOfferKey);
		offers["fast"].DeliveryDays.Should().Be(3);
		offers["fast"].GuaranteedDeliveryDays.Should().Be(5);
		offers["past"].DeliveryDays.Should().Be(0);
		offers["past"].GuaranteedDeliveryDays.Should().Be(0);
	}

	[Theory]
	[InlineData(false, true)]
	[InlineData(true, false)]
	public async Task Convert_SupplierWithoutRequiredDeliveryData_Throws(bool hasGuaranteedDate, bool hasOrderTill)
	{
		var now = DateTime.UtcNow;
		var position = Position("broken", now.AddDays(3), now.AddDays(5));
		position = position with
		{
			DeliveryInfo = position.DeliveryInfo! with
			{
				GuaranteedDeliveryDate = hasGuaranteedDate ? now.AddDays(5) : null,
				OrderTill = hasOrderTill ? now : null
			}
		};

		await FluentActions
			.Awaiting(() => Scope.ServiceProvider.GetRequiredService<ISupplierOfferConverterService>().ConvertAsync(
				ProductId,
				StorageCode,
				ArmtekMarketSource.SourceKey,
				[position],
				CancellationToken))
			.Should()
			.ThrowAsync<InvalidOperationException>();
	}

	private MarketSourcePosition Position(string id, DateTime deliveryDate, DateTime guaranteedDate)
		=> new()
		{
			Id = id,
			PurchaseInfo = new PurchaseInfo
			{
				AvailableQuantity = 5,
				MinimumPurchaseQuantity = 1,
				QuantityCoefficient = 1,
				PriceInfo = new PriceInfo { Price = 100m, CurrencyCode = CurrencyCode }
			},
			DeliveryInfo = new DeliveryInfo
			{
				DeliveryDate = deliveryDate,
				GuaranteedDeliveryDate = guaranteedDate,
				DeliveryProbability = 90,
				OrderTill = deliveryDate
			}
		};
}
