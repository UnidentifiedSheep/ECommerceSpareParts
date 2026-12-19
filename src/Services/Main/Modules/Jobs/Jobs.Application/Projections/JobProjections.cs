using System.Globalization;
using System.Linq.Expressions;
using Application.Common.Attributes;
using Application.Common.Dtos;
using Application.Common.Interfaces.Projections;
using CronExpressionDescriptor;
using Domain.CommonEntities.Job;
using Main.Modules.Jobs.Application.Extensions;

namespace Main.Modules.Jobs.Application.Projections;

[Lifetime(Lifetime.Singleton)]
public sealed class JobDtoProjectionProvider : ProjectionProviderBase<Job, JobDto>
{
	public override Expression<Func<Job, JobDto>> Projection { get; } = job => new JobDto
	{
		Attempts = job.Attempts,
		CreatedAt = job.CreatedAt,
		SystemName = job.SystemName,
		CreatedBy = job.WhoCreated,
		ErrorMessage = job.ErrorMessage,
		MaxAttempts = job.MaxAttempts,
		Id = job.Id,
		Kind = job.GetKind(),
		IsStep = job.MultiStepJobId != null,
		MultiStepJobId = job.MultiStepJobId,
		StepKey = job.StepKey,
		InputInitialized = job.InputInitialized,
		LockedAt = job.LockedAt,
		Status = job.Status,
		UpdatedAt = job.UpdatedAt
	};
}

[Lifetime(Lifetime.Singleton)]
public sealed class JobScheduleDtoProjectionProvider : ProjectionProviderBase<JobSchedule, JobScheduleDto>
{
	public override Expression<Func<JobSchedule, JobScheduleDto>> Projection { get; } = schedule =>
		new JobScheduleDto
		{
			Id = schedule.Id,
			Name = schedule.Name,
			Description = schedule.Description,
			Cron = schedule.Cron,
			LocalizedCron = ExpressionDescriptor.GetDescription(
				schedule.Cron,
				new Options
				{
					DayOfWeekStartIndexZero = true,
					Use24HourTimeFormat = true,
					Locale = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
				}),
			InputState = schedule.InputState,
			LastQueuedAt = schedule.LastQueuedAt,
			MaxAttempts = schedule.MaxAttempts,
			NextRunAt = schedule.NextRunAt,
			JobSystemName = schedule.JobSystemName,
			Enabled = schedule.Enabled
		};
}
