using MarketSources.Interfaces;
using NamedObject.Core.Base;

namespace Main.Modules.Suppliers.Application;

public sealed class SuppliersNamedObjectGroupRegistry : NamedObjectGroupRegistryBase
{
	public SuppliersNamedObjectGroupRegistry()
		=> Register<IMarketSource>("MarketSource");
}
