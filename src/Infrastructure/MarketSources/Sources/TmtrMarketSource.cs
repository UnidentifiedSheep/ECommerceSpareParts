using Locan.Core.Interfaces;
using MarketSources.Enums;
using MarketSources.Interfaces;
using MarketSources.Models;

namespace MarketSources.Sources;

public sealed class TmtrMarketSource : IMarketSource
{
	public const string Name = "Tmtr";

	public static readonly MarketSourceKey SourceKey = new(Name);

	public MarketSourceKey Key => SourceKey;

	public MarketSourceRoles Roles => MarketSourceRoles.Supplier;

	public string SystemName => Name;

	public ILocalizableMessage NameLocalizationMessage => MarketSourceTmtrNameMessage.Instance;
}
