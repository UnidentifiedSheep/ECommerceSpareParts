using Application.Common.Dtos;
using Application.Common.Exceptions;
using Application.Common.Interfaces.Services;
using Application.Common.Models;
using Domain.CommonEntities.Job;
using FluentAssertions;
using Main.Modules.Jobs.Application.Interfaces;
using Main.Modules.Jobs.Application.Services.Job;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.Jobs.Integration;

public sealed class JobScheduleServiceTests(CombinedContainerFixture fixture)
	: IntegrationTest(fixture)
{
	private static readonly DateTimeOffset UtcNow = new(
		2026,
		8,
		21,
		10,
		2,
		30,
		TimeSpan.Zero);

	private IJobScheduleService Service => Scope.ServiceProvider.GetRequiredService<IJobScheduleService>();

	public override async ValueTask InitializeAsync()
	{
		await base.InitializeAsync();
		Scope.ServiceProvider.GetRequiredService<TestTimeProvider>().SetUtcNow(UtcNow);
	}

	[Fact]
	public async Task Create_ValidSchedule_PersistsAndCalculatesNextRun()
	{
		var id = await Service.CreateScheduleAsync(
			new NewJobScheduleDto
			{
				Name = "Test schedule",
				JobSystemName = JobScheduleTestLrt.LrtName,
				InputState = "{\"Value\":1}",
				MaxAttempts = 5,
				Cron = "*/5 * * * *",
				Enabled = true
			},
			CancellationToken);

		Context.ChangeTracker.Clear();
		var schedule =
			await Context.Set<JobSchedule>().AsNoTracking().SingleAsync(x => x.Id == id, CancellationToken);

		schedule.Enabled.Should().BeTrue();
		schedule.MaxAttempts.Should().Be(5);
		schedule.InputState.Should().Contain("1");
		schedule
			.NextRunAt
			.Should()
			.Be(
				new DateTime(
					2026,
					8,
					21,
					10,
					5,
					0,
					DateTimeKind.Utc));
	}

	[Fact]
	public async Task Update_CronChanged_PersistsAndRecalculatesNextRun()
	{
		var schedule = await AddScheduleAsync(true);

		await Service.UpdateScheduleAsync(
			schedule.Id,
			new PatchJobScheduleDto
			{
				Cron = PatchField<string>.From("*/5 * * * *")
			},
			CancellationToken);

		Context.ChangeTracker.Clear();
		var updated = await Context
			.Set<JobSchedule>()
			.AsNoTracking()
			.SingleAsync(x => x.Id == schedule.Id, CancellationToken);

		updated.Cron.Should().Be("*/5 * * * *");
		updated
			.NextRunAt
			.Should()
			.Be(
				new DateTime(
					2026,
					8,
					21,
					10,
					5,
					0,
					DateTimeKind.Utc));
	}

	[Fact]
	public async Task Update_Disable_PersistsDisabledState()
	{
		var schedule = await AddScheduleAsync(true);

		await Service.UpdateScheduleAsync(
			schedule.Id,
			new PatchJobScheduleDto
			{
				Enabled = PatchField<bool>.From(false)
			},
			CancellationToken);

		Context.ChangeTracker.Clear();
		var updated = await Context
			.Set<JobSchedule>()
			.AsNoTracking()
			.SingleAsync(x => x.Id == schedule.Id, CancellationToken);

		updated.Enabled.Should().BeFalse();
	}

	[Fact]
	public async Task Remove_ExistingSchedule_DeletesIt()
	{
		var schedule = await AddScheduleAsync();

		await Service.RemoveScheduleAsync(schedule.Id, CancellationToken);

		Context.ChangeTracker.Clear();
		(await Context.Set<JobSchedule>()
				.AsNoTracking()
				.AnyAsync(x => x.Id == schedule.Id, CancellationToken))
			.Should()
			.BeFalse();
	}

	[Fact]
	public async Task Update_MissingSchedule_ThrowsNotFound()
	{
		var action = () => Service.UpdateScheduleAsync(Guid.NewGuid(), new PatchJobScheduleDto());

		await action.Should().ThrowAsync<JobScheduleNotFoundException>();
	}

	[Fact]
	public async Task Remove_MissingSchedule_ThrowsNotFound()
	{
		var action = () => Service.RemoveScheduleAsync(Guid.NewGuid());

		await action.Should().ThrowAsync<JobScheduleNotFoundException>();
	}

	[Fact]
	public async Task QueueDue_DueSchedule_RecordsScheduleLagOnce()
	{
		await AddScheduleAsync(true, UtcNow.UtcDateTime.AddSeconds(-90));
		var metrics = new Mock<IJobsMetrics>();

		var queued = await CreateServiceWith(metrics.Object).QueueDueSchedulesAsync(10, CancellationToken);

		queued.Should().Be(1);
		metrics.Verify(x => x.ScheduleLag(JobScheduleTestLrt.LrtName, TimeSpan.FromSeconds(90)), Times.Once);
		metrics.Verify(x => x.ScheduleLag(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Once);
	}

	[Fact]
	public async Task QueueDue_NoDueSchedules_DoesNotRecordScheduleLag()
	{
		await AddScheduleAsync(true);
		var metrics = new Mock<IJobsMetrics>();

		var queued = await CreateServiceWith(metrics.Object).QueueDueSchedulesAsync(10, CancellationToken);

		queued.Should().Be(0);
		metrics.Verify(x => x.ScheduleLag(It.IsAny<string>(), It.IsAny<TimeSpan>()), Times.Never);
	}

	private JobScheduleService CreateServiceWith(IJobsMetrics metrics)
		=> ActivatorUtilities.CreateInstance<JobScheduleService>(Scope.ServiceProvider, metrics);

	private async Task<JobSchedule> AddScheduleAsync(bool enabled = false, DateTime? nextRunAt = null)
	{
		var schedule = JobSchedule.Create(
			"Test schedule",
			null,
			JobScheduleTestLrt.LrtName,
			"{\"Value\":1}",
			3,
			"0 * * * *");

		if (enabled)
			schedule.Enable();
		schedule.SetNextRunAt(nextRunAt ?? UtcNow.UtcDateTime.AddHours(1));

		await Context.AddAsync(schedule);
		await Context.SaveChangesAsync();
		Context.ChangeTracker.Clear();
		return schedule;
	}
}
