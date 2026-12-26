using MarketSources.Enums;
using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace MarketSources.Interfaces;

public interface IMarketSource : INamedObject
{
	MarketSourceKey Key { get; }

	MarketSourceRoles Roles { get; }
}
