using Domain.CommonEnums;

namespace Main.Modules.Jobs.Application.Models.Metrics;

public static class JobOutcomes
{
	public const string Succeeded = "succeeded";
	public const string Failed = "failed";
	public const string Cancelled = "cancelled";
	public const string Waiting = "waiting";
	public const string Abandoned = "abandoned";
	public const string Error = "error";

	public static string FromStatus(JobStatus status)
		=> status switch
		{
			JobStatus.Succeeded => Succeeded,
			JobStatus.Failed => Failed,
			JobStatus.Cancelled => Cancelled,
			JobStatus.Waiting => Waiting,
			_ => Abandoned
		};
}
