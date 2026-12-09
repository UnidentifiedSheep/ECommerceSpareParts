using GraphQL.Common.Extensions;
using Main.Api.GraphQl.Jobs.Types;
using Main.Api.GraphQl.Mutations;
using Main.Api.GraphQl.Queries;

namespace Main.Api.GraphQl;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddGraphQlServices(this IServiceCollection services, string name)
	{
		services.AddCommonGraphQl(name)
			.AddMutationType<RootMutation>()
			.AddQueryType<RootQuery>()
			.AddMainGraphQL()
			.AddType<GqlSingleRunJob>()
			.AddType<GqlMultiStepJob>()
			.AddType<GqlSingleRunJobInfo>()
			.AddType<GqlMultiStepJobInfo>();

		return services;
	}
}
