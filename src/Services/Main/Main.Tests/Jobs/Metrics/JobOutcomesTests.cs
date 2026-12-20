using Domain.CommonEnums;
using FluentAssertions;
using Main.Modules.Jobs.Application.Models.Metrics;

namespace Tests.Jobs.Metrics;

public sealed class JobOutcomesTests
{
	[Theory]
	[InlineData(JobStatus.Succeeded, JobOutcomes.Succeeded)]
	[InlineData(JobStatus.Failed, JobOutcomes.Failed)]
	[InlineData(JobStatus.Cancelled, JobOutcomes.Cancelled)]
	[InlineData(JobStatus.Waiting, JobOutcomes.Waiting)]
	[InlineData(JobStatus.Pending, JobOutcomes.Abandoned)]
	[InlineData(JobStatus.Locked, JobOutcomes.Abandoned)]
	[InlineData(JobStatus.Processing, JobOutcomes.Abandoned)]
	[InlineData(JobStatus.CancellationRequested, JobOutcomes.Abandoned)]
	[InlineData(JobStatus.Blocked, JobOutcomes.Abandoned)]
	public void FromStatus_MapsStatusToOutcome(JobStatus status, string expected)
		=> JobOutcomes.FromStatus(status).Should().Be(expected);

	[Fact]
	public void FromStatus_CoversEveryStatus()
		=> Enum.GetValues<JobStatus>().Should().HaveCount(9);
}
