using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.Interfaces.Cache;
using Pricing.Application.Queries.PriceApplier;
using Pricing.Application.Queries.PriceApplier.GetPriceAppliers;
using Pricing.Application.Services.Pricing.PricePolicies.PriceAppliers;
using Pricing.Entities.Enums;
using Pricing.Entities.Exceptions;
using Tests.Abstractions.Test;
using Tests.Extensions;
using Tests.PricingTests.DataBuilders.PriceAppliers;
using Tests.TestContainers.Combined;

namespace Tests.PricingTests.HandlerTests.PriceAppliers;

public class GetPriceAppliersTests(CombinedContainerFixture fixture) : IntegrationTest(fixture)
{
	[Fact]
	public async Task ConfigurationSnapshot_IncludesRegistryOnlyLocalAppliers()
	{
		var provider = Scope.ServiceProvider.GetRequiredService<IPriceApplierProvider>();

		var configuration = await provider.GetConfigurationAsync(CancellationToken);

		var markup = configuration.Appliers.Single(x => x.SystemName == nameof(MarkupApplier));
		markup.IsDynamic.Should().BeFalse();
		markup.States.Should().HaveCount(2);
		markup.States.Should().OnlyContain(x => x.Enabled && x.Order == 0);
		markup
			.States
			.Select(x => x.Usage)
			.Should()
			.BeEquivalentTo([PriceApplierUsage.Supplier, PriceApplierUsage.OurWarehouse]);
		configuration.Version.Should().HaveLength(64);
	}

	[Fact]
	public async Task BySystemName_ReturnsRegistryOnlyLocalApplier()
	{
		var result = await Mediator.Send(
			new GetPriceApplierQuery(nameof(PriceRoundingApplier)),
			CancellationToken);

		result.Applier.SystemName.Should().Be(nameof(PriceRoundingApplier));
		result.Applier.Name.Should().NotBe(result.Applier.SystemName);
		result.Applier.IsDynamic.Should().BeFalse();
		result
			.Applier
			.States
			.Select(x => x.Usage)
			.Should()
			.BeEquivalentTo([PriceApplierUsage.Supplier, PriceApplierUsage.OurWarehouse]);
	}

	[Fact]
	public async Task BySystemName_ReturnsPersistedDynamicApplier()
	{
		var applier = await new PriceApplierDataBuilder(Faker)
			.WithName("Requested dynamic applier")
			.WithState(
				PriceApplierUsage.Supplier,
				50,
				false)
			.BuildAndAddToDb(Context, CancellationToken);

		var result = await Mediator.Send(new GetPriceApplierQuery(applier.SystemName), CancellationToken);

		result.Applier.SystemName.Should().Be(applier.SystemName);
		result.Applier.Name.Should().Be("Requested dynamic applier");
		result.Applier.IsDynamic.Should().BeTrue();
		result
			.Applier
			.States
			.Should()
			.ContainSingle(x => x.Usage == PriceApplierUsage.Supplier && x.Order == 50 && !x.Enabled);
	}

	[Fact]
	public async Task BySystemName_ReturnsPersistedStateForLocalApplier()
	{
		await new PriceApplierDataBuilder(Faker)
			.WithSystemName(nameof(MarkupApplier))
			.AsLocal()
			.WithState(
				PriceApplierUsage.Supplier,
				999,
				false)
			.BuildAndAddToDb(Context, CancellationToken);

		var result = await Mediator.Send(new GetPriceApplierQuery(nameof(MarkupApplier)), CancellationToken);

		result.Applier.IsDynamic.Should().BeFalse();
		result.Applier.Name.Should().NotBe(result.Applier.SystemName);
		result
			.Applier
			.States
			.Should()
			.Contain(x => x.Usage == PriceApplierUsage.Supplier && x.Order == 0 && !x.Enabled);
		result
			.Applier
			.States
			.Should()
			.Contain(x => x.Usage == PriceApplierUsage.OurWarehouse && x.Order == 0 && !x.Enabled);
	}

	[Fact]
	public async Task BySystemName_MissingApplier_ThrowsNotFoundException()
	{
		var query = new GetPriceApplierQuery($"missing-{Faker.Random.Guid():N}");

		await Assert.ThrowsAsync<PriceApplierNotFoundException>(() => Mediator.Send(
			query,
			CancellationToken));
	}

	[Fact]
	public async Task ForUsage_ReturnsLocalAndDynamicAppliersIncludingDisabled()
	{
		var enabledDynamic = await new PriceApplierDataBuilder(Faker)
			.WithState(PriceApplierUsage.Supplier, 50)
			.BuildAndAddToDb(Context, CancellationToken);
		var disabledDynamic = await new PriceApplierDataBuilder(Faker)
			.WithState(
				PriceApplierUsage.Supplier,
				60,
				false)
			.BuildAndAddToDb(Context, CancellationToken);
		var otherUsageDynamic = await new PriceApplierDataBuilder(Faker)
			.WithState(PriceApplierUsage.OurWarehouse, 70)
			.BuildAndAddToDb(Context, CancellationToken);
		await new PriceApplierDataBuilder(Faker)
			.WithSystemName(nameof(MarkupApplier))
			.AsLocal()
			.WithState(
				PriceApplierUsage.Supplier,
				0,
				false)
			.BuildAndAddToDb(Context, CancellationToken);

		var result = await Mediator.Send(
			new GetPriceAppliersQuery(PriceApplierUsage.Supplier),
			CancellationToken);

		result
			.Appliers
			.Should()
			.Contain(x =>
				x.SystemName == nameof(MarkupApplier) && x.Name != x.SystemName && !x.IsDynamic &&
				!x.States.Single().Enabled);
		result
			.Appliers
			.Should()
			.Contain(x =>
				x.SystemName == nameof(PriceRoundingApplier) && !x.IsDynamic && x.States.Single().Enabled);
		result
			.Appliers
			.Should()
			.Contain(x =>
				x.SystemName == enabledDynamic.SystemName && x.Name == enabledDynamic.Name && x.IsDynamic &&
				x.States.Single().Enabled);
		result
			.Appliers
			.Should()
			.Contain(x =>
				x.SystemName == disabledDynamic.SystemName && x.IsDynamic && !x.States.Single().Enabled);
		result.Appliers.Should().NotContain(x => x.SystemName == otherUsageDynamic.SystemName);
		result
			.Appliers
			.Should()
			.OnlyContain(x => x.States.Count == 1 && x.States[0].Usage == PriceApplierUsage.Supplier);
	}

	[Fact]
	public async Task WithPersistedLocalMissingUsage_ReturnsItDisabled()
	{
		await new PriceApplierDataBuilder(Faker)
			.WithSystemName(nameof(MarkupApplier))
			.AsLocal()
			.WithState(PriceApplierUsage.OurWarehouse, 0)
			.BuildAndAddToDb(Context, CancellationToken);

		var result = await Mediator.Send(
			new GetPriceAppliersQuery(PriceApplierUsage.Supplier),
			CancellationToken);

		var markup = result.Appliers.Single(x => x.SystemName == nameof(MarkupApplier));
		markup.States.Should().ContainSingle();
		markup.States[0].Usage.Should().Be(PriceApplierUsage.Supplier);
		markup.States[0].Order.Should().Be(0);
		markup.States[0].Enabled.Should().BeFalse();
	}
}

public class
	GetPriceAppliersValidationTests : ValidationTest<GetPriceAppliersValidation, GetPriceAppliersQuery>
{
	[Fact]
	public async Task WithInvalidUsage_FailsValidation()
	{
		var query = new GetPriceAppliersQuery((PriceApplierUsage)int.MaxValue);

		var result = await ValidateAsync(query);
		result.ShouldHaveValidationErrorFor(x => x.Usage);
	}
}
