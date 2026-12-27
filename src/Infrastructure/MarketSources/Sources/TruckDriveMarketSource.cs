using Locan.Core.Interfaces;
using MarketSources.Enums;
using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class TruckDriveMarketSource : IMarketSource
{
	public const string Name = "TruckDrive";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public MarketSourceRoles Roles => MarketSourceRoles.Competitor;

	public string SystemName => Name;

	public ILocalizableMessage NameLocalizationMessage => MarketSourceTruckDriveNameMessage.Instance;
}
