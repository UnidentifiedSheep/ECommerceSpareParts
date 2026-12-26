using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class ArmtekMarketSource : IMarketSource
{
	public const string Name = "Armtek";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public string SystemName => Name;
}
