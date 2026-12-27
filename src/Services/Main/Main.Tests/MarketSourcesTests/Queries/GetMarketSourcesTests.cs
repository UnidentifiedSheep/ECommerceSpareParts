using FluentAssertions;
using Main.Modules.MarketSources.Application.Queries;
using MarketSources.Enums;
using MarketSources.Sources;

namespace Tests.MarketSourcesTests.Queries;

public sealed class GetMarketSourcesTests : ServiceTest
{
	[Fact]
	public async Task WithoutRoles_ReturnsAllSourcesWithNames()
	{
		var result = await Mediator.Send(new GetMarketSourcesQuery(MarketSourceRoles.None), CancellationToken);

		result.Sources.Select(source => source.Key.Value)
			.Should()
			.BeEquivalentTo(
				ArmtekMarketSource.Name,
				FavoritPartsMarketSource.Name,
				TmtrMarketSource.Name,
				TruckDriveMarketSource.Name,
				OurWarehouseMarketSource.Name);
		result.Sources.Select(source => source.Name)
			.Should()
			.BeEquivalentTo("Armtek", "Favorit", "TMTR", "TruckDrive", "Наш склад");
		var warehouse = result.Sources.Single(source => source.Key == OurWarehouseMarketSource.SourceKey);
		warehouse.Roles.Should().ContainSingle().Which.Role.Should().Be(MarketSourceRoles.Own);
	}

	[Fact]
	public async Task WithCompetitorRole_ReturnsOnlyCompetitors()
	{
		var result = await Mediator.Send(new GetMarketSourcesQuery(MarketSourceRoles.Competitor), CancellationToken);

		result.Sources.Should().ContainSingle().Which.Key.Should().Be(TruckDriveMarketSource.SourceKey);
	}

	[Fact]
	public async Task WithRole_ReturnsOnlyMatchingSources()
	{
		var result = await Mediator.Send(new GetMarketSourcesQuery(MarketSourceRoles.Supplier), CancellationToken);

		result.Sources.Should().HaveCount(3);
		result.Sources.Should().NotContain(source => source.Key == OurWarehouseMarketSource.SourceKey);
		result.Sources.SelectMany(source => source.Roles).Should().OnlyContain(role => role.Name == "Поставщик");
	}
}
