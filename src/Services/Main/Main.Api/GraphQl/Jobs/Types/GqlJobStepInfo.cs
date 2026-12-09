using Application.Common.Dtos;
using HotChocolate;
using Main.Api.GraphQl.Jobs.DataLoaders;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("JobStepInfo")]
public sealed record GqlJobStepInfo(
	[property: GraphQLIgnore]
	JobStepInfoDto Step)
{
	[GraphQLName("key")]
	public string Key => Step.Key;

	[GraphQLName("maxAttempts")]
	public int? MaxAttempts => Step.MaxAttempts;

	[GraphQLName("dependsOn")]
	public IReadOnlyList<string> DependsOn => Step.DependsOn;

	[GraphQLName("info")]
	public async Task<GqlJobInfo> GetInfoAsync(
		IJobInfoBySystemNameDataLoader loader,
		CancellationToken cancellationToken)
	{
		var info = await loader.LoadAsync(Step.SystemName, cancellationToken)
			?? throw new InvalidOperationException($"Job info for '{Step.SystemName}' was not found.");
		return GqlJobInfo.Create(info);
	}
}
