using Application.Common.Dtos;
using HotChocolate;
using Main.Api.GraphQl.Jobs.DataLoaders;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("MultiStepJob")]
public sealed class GqlMultiStepJob : GqlJob
{
	public GqlMultiStepJob(Guid id) : base(id)
	{
	}

	public GqlMultiStepJob(JobDto dto) : base(dto)
	{
	}

	[GraphQLName("steps")]
	public async Task<IReadOnlyList<GqlJob>> GetStepsAsync(
		IJobStepsByMultiStepJobIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await LoadStepsAsync(loader, cancellationToken))
			.Select(Create)
			.ToArray();

	[GraphQLName("stepsSummary")]
	public async Task<GqlJobStepsSummary> GetStepsSummaryAsync(
		IJobStepsByMultiStepJobIdDataLoader loader,
		CancellationToken cancellationToken)
		=> new(await LoadStepsAsync(loader, cancellationToken));

	private async Task<IReadOnlyList<JobDto>> LoadStepsAsync(
		IJobStepsByMultiStepJobIdDataLoader loader,
		CancellationToken cancellationToken)
		=> await loader.LoadAsync(Id, cancellationToken) ?? [];
}
