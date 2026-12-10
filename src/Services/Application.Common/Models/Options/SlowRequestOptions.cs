namespace Application.Common.Models.Options;

public sealed class SlowRequestOptions
{
	public const string SectionName = "SlowRequests";

	public TimeSpan Threshold { get; set; } = TimeSpan.FromSeconds(1);
}
