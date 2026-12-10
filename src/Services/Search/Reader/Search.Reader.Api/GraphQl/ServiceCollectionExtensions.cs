using GraphQL.Common.Extensions;
using Search.Reader.Api.GraphQl.Queries.Root;

namespace Search.Reader.Api.GraphQl;

public static class ServiceCollectionExtensions
{
	public static IServiceCollection AddGraphQlServices(this IServiceCollection services, string name)
	{
		services.AddCommonGraphQl(name)
			.AddSortTypePrefix("Search")
			.AddQueryType<Query>();

		return services;
	}
}
