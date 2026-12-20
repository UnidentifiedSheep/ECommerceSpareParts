using Application.Common.Attributes;
using Application.Common.Exceptions;
using Application.Common.Interfaces;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Interfaces.Services;
using Application.Common.Models;
using Domain.CommonEnums;
using Main.Modules.Jobs.Application.Extensions;
using NamedObject.Core.Interfaces;

namespace Main.Modules.Jobs.Application.Commands.Jobs;

[Transactional]
[AutoSave]
public record CreateJobCommand(string SystemName, string InputState, int MaxAttempts)
	: ICommand<CreateJobResult>;

public record CreateJobResult(Guid JobId, JobKind Kind);

public class CreateJobHandler(
	IJobService jobService,
	INamedObjectRegistry<ILrtNamedObject> registry)
	: ICommandHandler<CreateJobCommand, CreateJobResult>
{
	public async Task<CreateJobResult> Handle(
		CreateJobCommand request,
		CancellationToken cancellationToken)
	{
		if (registry.TryGetBySystemName(request.SystemName) is { IsUserLaunchable: false })
			throw new LrtNotUserLaunchableException(request.SystemName);

		var jobIds = await jobService.TryEnqueueJobsAsync(
			[
				new JobItem(
					request.SystemName,
					request.InputState,
					request.MaxAttempts)
			],
			cancellationToken);

		if (jobIds.Count != 1)
			throw new InvalidOperationException("The requested job was not enqueued.");

		return new CreateJobResult(jobIds[0], registry.GetBySystemName(request.SystemName).GetKind());
	}
}
