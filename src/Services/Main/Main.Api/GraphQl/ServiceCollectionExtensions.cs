using GraphQL.Common.Extensions;
using Main.Api.GraphQl.History;
using Main.Api.GraphQl.Jobs.Types;
using Main.Api.GraphQl.MarketSources;
using Main.Api.GraphQl.Mutations;
using Main.Api.GraphQl.Queries;
using Main.Modules.History.Abstractions.Interfaces;

namespace Main.Api.GraphQl;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddGraphQlServices(this IServiceCollection services, string name)
	{
		services.AddCommonGraphQl(name)
			.AddMarketSourceTypes()
			.AddMutationType<RootMutation>()
			.AddQueryType<RootQuery>()
			.AddMainGraphQL()
			.AddType<GqlSingleRunJob>()
			.AddType<GqlMultiStepJob>()
			.AddType<GqlSingleRunJobInfo>()
			.AddType<GqlMultiStepJobInfo>()
			.ConfigureSchema((provider, schema) =>
				HistorySchema.Configure(
					registry: provider
						.GetRootServiceProvider()
						.GetRequiredService<IEntityHistoryRegistry>(),
					schema: schema));

		return services;
	}
}
