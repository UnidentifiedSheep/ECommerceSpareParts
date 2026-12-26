using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using Main.Api.GraphQl.MarketSources.Types;
using MarketSources.Models;

namespace Main.Api.GraphQl.MarketSources;

public static class RequestExecutorBuilderExtensions
{
	public static IRequestExecutorBuilder AddMarketSourceTypes(this IRequestExecutorBuilder builder)
		=> builder
			.AddType<MarketSourceRoleType>()
			.BindRuntimeType<MarketSourceKey, StringType>()
			.AddTypeConverter<MarketSourceKey, string>(key => key.Value)
			.AddTypeConverter<string, MarketSourceKey>(value => new MarketSourceKey(value));
}
