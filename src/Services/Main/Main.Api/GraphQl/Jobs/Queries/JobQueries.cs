using Application.Common.Dtos;
using Application.Common.Interfaces;
using Enums;
using GraphQL.Common.Attributes;
using GraphQL.Common.Extensions;
using HotChocolate;
using HotChocolate.Types.Composite;
using Main.Api.GraphQl.Jobs.DataLoaders;
using Main.Api.GraphQl.Jobs.Types;
using Main.Api.GraphQl.Jobs.Types.Inputs;
using Main.Modules.Jobs.Application.Queries.Jobs;
using Main.Modules.Jobs.Application.Queries.Jobs.GetJobs;
using MediatR;

namespace Main.Api.GraphQl.Jobs.Queries;

public sealed class JobQueries
{
	[GraphQLName("available")]
	[RequireAllPermissions(PermissionCodes.JOBS_GET)]
	public async Task<IReadOnlyList<GqlJobInfo>> GetAvailableAsync(
		ISender sender,
		CancellationToken cancellationToken)
		=> (await sender.Send(new GetJobInfosQuery(), cancellationToken))
			.Jobs
			.Select(x => GqlJobInfo.Create(x.Value))
			.ToList();

	[GraphQLName("byId")]
	[Lookup]
	[RequireAllPermissions(PermissionCodes.JOBS_GET)]
	public async Task<GqlJob?> GetByIdAsync(
		Guid id,
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
	{
		var job = await loader.LoadAsync(id, cancellationToken);
		return job is null ? null : GqlJob.Create(job);
	}

	[GraphQLName("byIds")]
	[RequireAllPermissions(PermissionCodes.JOBS_GET)]
	public async Task<IReadOnlyList<GqlJob>> GetByIdsAsync(
		IReadOnlyCollection<Guid> ids,
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await loader.LoadAsync(ids, cancellationToken))
			.OfType<JobDto>()
			.Select(GqlJob.Create)
			.ToArray();

	[GraphQLName("search")]
	[RequireAllPermissions(PermissionCodes.JOBS_GET)]
	public async Task<IReadOnlyList<GqlJob>> SearchAsync(
		GqlSearchJobsInput input,
		ISender sender,
		CancellationToken cancellationToken)
	{
		var result = await sender.Send(
			new GetJobsQuery(
				input.Pagination,
				input.SystemNames,
				input.Statuses,
				input.Kinds ?? [],
				input.IncludeSteps != true,
				input.SortBy.ToSortExpressions()),
			cancellationToken);
		return result.Jobs.Select(GqlJob.Create).ToArray();
	}
}
