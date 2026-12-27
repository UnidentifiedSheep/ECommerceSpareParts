using Locan.Core.Interfaces;
using MarketSources.Enums;
using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class FavoritPartsMarketSource : IMarketSource
{
	public const string Name = "FavoritParts";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public MarketSourceRoles Roles => MarketSourceRoles.Supplier;

	public string SystemName => Name;

	public ILocalizableMessage NameLocalizationMessage => MarketSourceFavoritPartsNameMessage.Instance;
}
