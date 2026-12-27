using Locan.Core.Interfaces;
using MarketSources.Enums;
using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class OurWarehouseMarketSource : IMarketSource
{
	public const string Name = "OurWarehouse";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public MarketSourceRoles Roles => MarketSourceRoles.Own;

	public string SystemName => Name;

	public ILocalizableMessage NameLocalizationMessage => MarketSourceOurWarehouseNameMessage.Instance;
}
