using Application.Common.Dtos;
using Domain.CommonEnums;
using GraphQL.Common.Types.Schema;
using HotChocolate;
using HotChocolate.Types;

namespace Main.Api.GraphQl.Jobs.Types;

[InterfaceType("JobInfo")]
public abstract class GqlJobInfo(JobInfoDto info)
{
	[GraphQLIgnore]
	public JobInfoDto Info { get; } = info;

	[GraphQLName("systemName")]
	public string SystemName => Info.SystemName;

	[GraphQLName("name")]
	public string Name => Info.Name;

	[GraphQLName("description")]
	public string Description => Info.Description;

	[GraphQLName("initStateSchema")]
	public GqlObjectSchema InitStateSchema => new(Info.InitStateSchema);

	[GraphQLIgnore]
	public static GqlJobInfo Create(JobInfoDto info)
		=> info.Kind == JobKind.MultiStep ? new GqlMultiStepJobInfo(info) : new GqlSingleRunJobInfo(info);
}
