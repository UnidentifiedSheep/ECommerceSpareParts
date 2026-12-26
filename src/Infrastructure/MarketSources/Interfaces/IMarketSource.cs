using MarketSources.Models;
using NamedObject.Core.Interfaces;

namespace MarketSources.Interfaces;

public interface IMarketSource : INamedObject
{
	MarketSourceKey Key { get; }
}
