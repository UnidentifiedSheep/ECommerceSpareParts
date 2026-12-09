using Application.Common.Dtos;
using Application.Common.Extensions;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Projections;
using Application.Common.Interfaces.Repositories;
using Domain.CommonEntities.Job;
using Microsoft.EntityFrameworkCore;

namespace Main.Modules.Jobs.Application.Queries.Jobs;

public sealed record GetJobStepsByMultiStepJobIdsQuery : IQuery<GetJobStepsByMultiStepJobIdsResult>
{
	public GetJobStepsByMultiStepJobIdsQuery(IEnumerable<Guid> multiStepJobIds)
		=> MultiStepJobIds = multiStepJobIds.Distinct().ToArray();

	public IReadOnlyList<Guid> MultiStepJobIds { get; }
}

public sealed record GetJobStepsByMultiStepJobIdsResult(IReadOnlyDictionary<Guid, IReadOnlyList<JobDto>> Steps);

public sealed class GetJobStepsByMultiStepJobIdsHandler(
	IReadRepository<Job, Guid> repository,
	IProjectionProvider<Job, JobDto> projection)
	: IQueryHandler<GetJobStepsByMultiStepJobIdsQuery, GetJobStepsByMultiStepJobIdsResult>
{
	public async Task<GetJobStepsByMultiStepJobIdsResult> Handle(
		GetJobStepsByMultiStepJobIdsQuery request,
		CancellationToken cancellationToken)
	{
		if (request.MultiStepJobIds.Count == 0)
			return new GetJobStepsByMultiStepJobIdsResult(new Dictionary<Guid, IReadOnlyList<JobDto>>());

		var steps = await repository.Query
			.Where(job => job.MultiStepJobId.HasValue && request.MultiStepJobIds.Contains(job.MultiStepJobId.Value))
			.OrderBy(job => job.CreatedAt)
			.Project(projection)
			.ToListAsync(cancellationToken);

		var stepsByParentId = steps.ToLookup(step => step.MultiStepJobId!.Value);

		var result = request.MultiStepJobIds.ToDictionary(
			id => id,
			IReadOnlyList<JobDto> (id) => stepsByParentId[id].ToArray());

		return new GetJobStepsByMultiStepJobIdsResult(result);
	}
}
