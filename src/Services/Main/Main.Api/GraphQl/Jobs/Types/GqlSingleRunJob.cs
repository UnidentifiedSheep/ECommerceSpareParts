using Application.Common.Dtos;
using HotChocolate;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("SingleRunJob")]
public sealed class GqlSingleRunJob : GqlJob
{
	public GqlSingleRunJob(Guid id) : base(id)
	{
	}

	public GqlSingleRunJob(JobDto dto) : base(dto)
	{
	}
}
