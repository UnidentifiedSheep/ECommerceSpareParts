using MarketSources.Enums;
using MarketSources.Extensions;
using MarketSources.Interfaces;
using MarketSources.Models;
using MarketSources.Sources;
using Moq;
using NamedObject.Core.Interfaces;

namespace Tests.Stubs;

internal static class MarketSourceRegistryStub
{
	private static readonly IMarketSource[] Sources =
	[
		new ArmtekMarketSource(),
		new FavoritPartsMarketSource(),
		new TmtrMarketSource(),
		new TruckDriveMarketSource(),
		new OurWarehouseMarketSource()
	];

	public static MarketSourceKey[] Keys { get; } = Sources
		.Where(source => source.HasAnyRole(MarketSourceRoles.Supplier))
		.Select(source => source.Key)
		.ToArray();

	public static INamedObjectRegistry<IMarketSource> Create()
	{
		var registry = new Mock<INamedObjectRegistry<IMarketSource>>();
		registry.Setup(x => x.All).Returns(Sources);

		return registry.Object;
	}
}
