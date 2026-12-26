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
		new TmtrMarketSource()
	];

	public static MarketSourceKey[] Keys { get; } = Sources.Select(source => source.Key).ToArray();

	public static INamedObjectRegistry<IMarketSource> Create()
	{
		var registry = new Mock<INamedObjectRegistry<IMarketSource>>();
		registry.Setup(x => x.All).Returns(Sources);

		return registry.Object;
	}
}
