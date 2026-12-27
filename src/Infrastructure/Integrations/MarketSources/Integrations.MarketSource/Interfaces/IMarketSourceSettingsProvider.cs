namespace Integrations.MarketSource.Interfaces;

public interface IMarketSourceSettingsProvider<TModel>
{
	Task<TModel> GetSettingsAsync(CancellationToken cancellationToken = default);
}
