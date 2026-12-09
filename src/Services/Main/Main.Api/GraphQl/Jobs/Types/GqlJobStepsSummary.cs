using Application.Common.Dtos;
using Domain.CommonEnums;
using HotChocolate;

namespace Main.Api.GraphQl.Jobs.Types;

[GraphQLName("JobStepsSummary")]
public sealed record GqlJobStepsSummary(
	[property: GraphQLIgnore]
	IReadOnlyList<JobDto> Steps)
{
	[GraphQLName("total")]
	public int Total => Steps.Count;

	[GraphQLName("blocked")]
	public int Blocked => Count(JobStatus.Blocked);

	[GraphQLName("pending")]
	public int Pending => Count(JobStatus.Pending);

	[GraphQLName("running")]
	public int Running => Count(
		JobStatus.Locked,
		JobStatus.Processing,
		JobStatus.Waiting,
		JobStatus.CancellationRequested);

	[GraphQLName("succeeded")]
	public int Succeeded => Count(JobStatus.Succeeded);

	[GraphQLName("failed")]
	public int Failed => Count(JobStatus.Failed);

	[GraphQLName("cancelled")]
	public int Cancelled => Count(JobStatus.Cancelled);

	private int Count(params JobStatus[] statuses) => Steps.Count(step => statuses.Contains(step.Status));
}
