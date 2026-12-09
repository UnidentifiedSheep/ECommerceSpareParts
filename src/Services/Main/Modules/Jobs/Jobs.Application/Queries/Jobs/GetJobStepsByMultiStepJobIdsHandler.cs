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

public sealed record GetJobStepsByMultiStepJobIdsResult(
	IReadOnlyDictionary<Guid, IReadOnlyList<JobStepDto>> Steps);

public sealed class GetJobStepsByMultiStepJobIdsHandler(
	IReadRepository<Job, Guid> jobRepository,
	IReadRepository<JobStepDependency, JobStepDependencyKey> dependencyRepository,
	IProjectionProvider<Job, JobDto> projection)
	: IQueryHandler<GetJobStepsByMultiStepJobIdsQuery, GetJobStepsByMultiStepJobIdsResult>
{
	public async Task<GetJobStepsByMultiStepJobIdsResult> Handle(
		GetJobStepsByMultiStepJobIdsQuery request,
		CancellationToken cancellationToken)
	{
		if (request.MultiStepJobIds.Count == 0)
			return new GetJobStepsByMultiStepJobIdsResult(new Dictionary<Guid, IReadOnlyList<JobStepDto>>());

		var steps = await jobRepository.Query
			.Where(job => job.MultiStepJobId.HasValue && request.MultiStepJobIds.Contains(job.MultiStepJobId.Value))
			.OrderBy(job => job.CreatedAt)
			.Project(projection)
			.ToListAsync(cancellationToken);

		var dependencies = await dependencyRepository.Query
			.Where(x => request.MultiStepJobIds.Contains(x.MultiStepJobId))
			.Select(x => new
			{
				x.StepId,
				x.DependsOnStepId
			})
			.ToListAsync(cancellationToken);

		var keysById = steps.ToDictionary(x => x.Id, GetKey);
		var dependsOnByStepId = dependencies.ToLookup(
			x => x.StepId,
			x => keysById[x.DependsOnStepId]);

		var result = request.MultiStepJobIds.ToDictionary(
			id => id,
			IReadOnlyList<JobStepDto> (id) => steps
				.Where(step => step.MultiStepJobId == id)
				.Select(step => new JobStepDto
				{
					Key = keysById[step.Id],
					Job = step,
					DependsOn = dependsOnByStepId[step.Id].ToArray()
				})
				.ToArray());

		return new GetJobStepsByMultiStepJobIdsResult(result);
	}

	private static string GetKey(JobDto step) => step.StepKey ?? step.Id.ToString();
}
