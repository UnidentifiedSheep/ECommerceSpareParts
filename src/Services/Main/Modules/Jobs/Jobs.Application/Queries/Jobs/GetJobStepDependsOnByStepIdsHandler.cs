using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Repositories;
using Domain.CommonEntities.Job;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Jobs.Application.Queries.Jobs;

public sealed record GetJobStepDependsOnByStepIdsQuery : IQuery<GetJobStepDependsOnByStepIdsResult>
{
	public GetJobStepDependsOnByStepIdsQuery(IEnumerable<Guid> stepIds) => StepIds = stepIds.Distinct().ToArray();

	public IReadOnlyList<Guid> StepIds { get; }
}

public sealed record GetJobStepDependsOnByStepIdsResult(IReadOnlyDictionary<Guid, IReadOnlyList<string>> DependsOn);

public sealed class GetJobStepDependsOnByStepIdsHandler(
	IReadRepository<JobStepDependency, JobStepDependencyKey> repository)
	: IQueryHandler<GetJobStepDependsOnByStepIdsQuery, GetJobStepDependsOnByStepIdsResult>
{
	public async Task<GetJobStepDependsOnByStepIdsResult> Handle(
		GetJobStepDependsOnByStepIdsQuery request,
		CancellationToken cancellationToken)
	{
		if (request.StepIds.Count == 0)
			return new GetJobStepDependsOnByStepIdsResult(new Dictionary<Guid, IReadOnlyList<string>>());

		var dependencies = await repository.Query
			.Where(x => request.StepIds.Contains(x.StepId))
			.Select(x => new
			{
				x.StepId,
				x.DependsOnStepId,
				x.DependsOnStep.StepKey
			})
			.ToListAsync(cancellationToken);

		var dependsOnByStepId = dependencies.ToLookup(
			x => x.StepId,
			x => x.StepKey ?? x.DependsOnStepId.ToString());

		var result = request.StepIds.ToDictionary(
			id => id,
			IReadOnlyList<string> (id) => dependsOnByStepId[id].ToArray());

		return new GetJobStepDependsOnByStepIdsResult(result);
	}
}
