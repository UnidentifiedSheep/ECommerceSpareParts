namespace Main.Modules.Jobs.Application.Models.Metrics;

public sealed record JobsStateSnapshot(
	IReadOnlyList<JobStatusCount> StatusCounts,
	IReadOnlyList<OldestPendingJob> OldestPending,
	int OverdueSchedules);
