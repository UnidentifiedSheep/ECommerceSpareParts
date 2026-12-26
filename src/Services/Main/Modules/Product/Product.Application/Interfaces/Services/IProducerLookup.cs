using MarketSources.Models;


namespace Main.Modules.Product.Application.Interfaces.Services;

public interface IProducerLookup
{
	int? ResolveId(string producer, MarketSourceKey? supplier = null);
}
