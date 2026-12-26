using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class TmtrMarketSource : IMarketSource
{
	public const string Name = "Tmtr";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public string SystemName => Name;
}
