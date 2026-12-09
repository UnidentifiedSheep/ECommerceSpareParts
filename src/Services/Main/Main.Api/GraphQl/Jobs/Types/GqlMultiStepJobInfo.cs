using Application.Common.Dtos;
using HotChocolate;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("MultiStepJobInfo")]
public sealed class GqlMultiStepJobInfo(JobInfoDto info) : GqlJobInfo(info)
{
	[GraphQLName("steps")]
	public IReadOnlyList<GqlJobStepInfo> Steps
		=> (Info.Steps ?? []).Select(step => new GqlJobStepInfo(step)).ToArray();
}
