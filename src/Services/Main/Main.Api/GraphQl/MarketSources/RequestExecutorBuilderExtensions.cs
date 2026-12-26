using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using MarketSources.Models;

namespace Main.Api.GraphQl.MarketSources;

public static class RequestExecutorBuilderExtensions
{
	public static IRequestExecutorBuilder AddMarketSourceKey(this IRequestExecutorBuilder builder)
		=> builder
			.BindRuntimeType<MarketSourceKey, StringType>()
			.AddTypeConverter<MarketSourceKey, string>(key => key.Value)
			.AddTypeConverter<string, MarketSourceKey>(value => new MarketSourceKey(value));
}
