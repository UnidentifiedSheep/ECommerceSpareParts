using Application.Common.Dtos;
using Application.Common.Exceptions;
using Domain.CommonEnums;
using Enums;
using GraphQL.Common.Attributes;
using HotChocolate;
using HotChocolate.Types;
using Main.Api.GraphQl.Jobs.DataLoaders;
using Main.Api.GraphQl.Types.User;
using Main.Modules.Jobs.Application.Queries.Jobs;
using MediatR;

namespace Main.Api.GraphQl.Jobs.Types;

[InterfaceType("Job")]
public abstract class GqlJob
{
	private JobDto? _dto;

	protected GqlJob(Guid id) => Id = id;

	protected GqlJob(JobDto dto)
	{
		_dto = dto;
		Id = dto.Id;
	}

	[GraphQLName("id")]
	public Guid Id { get; }

	[GraphQLName("isStep")]
	public async Task<bool> GetIsStepAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).IsStep;

	[GraphQLName("multiStepJob")]
	public async Task<GqlMultiStepJob?> GetMultiStepJobAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).MultiStepJobId is { } id ? new GqlMultiStepJob(id) : null;

	[GraphQLName("stepKey")]
	public async Task<string?> GetStepKeyAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).StepKey;

	[GraphQLName("dependsOn")]
	public async Task<IReadOnlyList<string>> GetDependsOnAsync(
		IJobByIdDataLoader loader,
		IJobStepDependsOnByStepIdDataLoader dependsOnLoader,
		CancellationToken cancellationToken)
	{
		if (!(await GetDtoAsync(loader, cancellationToken)).IsStep)
			return [];

		return await dependsOnLoader.LoadAsync(Id, cancellationToken) ?? [];
	}

	[GraphQLName("inputInitialized")]
	public async Task<bool> GetInputInitializedAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).InputInitialized;

	[GraphQLName("info")]
	public async Task<GqlJobInfo?> GetInfoAsync(
		IJobByIdDataLoader loader,
		IJobInfoBySystemNameDataLoader infoLoader,
		CancellationToken cancellationToken)
	{
		var systemName = (await GetDtoAsync(loader, cancellationToken)).SystemName;
		var info = await infoLoader.LoadAsync(systemName, cancellationToken);
		return info is null ? null : GqlJobInfo.Create(info);
	}

	[GraphQLName("status")]
	public async Task<JobStatus> GetStatusAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).Status;

	[GraphQLName("attempts")]
	public async Task<int> GetAttemptsAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).Attempts;

	[GraphQLName("maxAttempts")]
	public async Task<int> GetMaxAttemptsAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).MaxAttempts;

	[GraphQLName("errorMessage")]
	public async Task<string?> GetErrorMessageAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).ErrorMessage;

	[GraphQLName("lockedAt")]
	public async Task<DateTime?> GetLockedAtAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).LockedAt;

	[GraphQLName("createdAt")]
	public async Task<DateTime> GetCreatedAtAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).CreatedAt;

	[GraphQLName("updatedAt")]
	public async Task<DateTime> GetUpdatedAtAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).UpdatedAt;

	[GraphQLName("createdBy")]
	public async Task<GqlUser?> GetCreatedByAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> (await GetDtoAsync(loader, cancellationToken)).CreatedBy is { } id ? new GqlUser(id) : null;

	[GraphQLName("state")]
	[RequireAllPermissions(PermissionCodes.JOBS_GET)]
	public async Task<GqlJobState> GetStateAsync(ISender sender, CancellationToken cancellationToken)
		=> new(await sender.Send(new GetJobStateQuery(Id), cancellationToken));

	[GraphQLIgnore]
	public static GqlJob Create(JobDto dto)
		=> dto.Kind == JobKind.MultiStep ? new GqlMultiStepJob(dto) : new GqlSingleRunJob(dto);

	[GraphQLIgnore]
	public static GqlJob Create(Guid id, JobKind kind)
		=> kind == JobKind.MultiStep ? new GqlMultiStepJob(id) : new GqlSingleRunJob(id);

	private async Task<JobDto> GetDtoAsync(
		IJobByIdDataLoader loader,
		CancellationToken cancellationToken)
		=> _dto ??= await loader.LoadAsync(Id, cancellationToken)
			?? throw new JobNotFoundException(Id);
}
