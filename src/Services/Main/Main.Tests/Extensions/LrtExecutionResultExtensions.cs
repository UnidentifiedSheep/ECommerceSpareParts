using Domain.CommonEnums;
using FluentAssertions;
using Tests.Jobs;

namespace Tests.Extensions;

public static class LrtExecutionResultExtensions
{
	public static LrtExecutionResult ShouldSucceed(this LrtExecutionResult execution)
	{
		execution.Job.Status.Should().Be(JobStatus.Succeeded, execution.Job.ErrorMessage);
		return execution;
	}

	public static LrtExecutionResult<TState> ShouldSucceed<TState>(this LrtExecutionResult<TState> execution)
		where TState : class
	{
		execution.Raw.ShouldSucceed();
		return execution;
	}

	public static LrtExecutionResult ShouldBeInterrupted(this LrtExecutionResult execution)
	{
		execution.Job.Status.Should().Be(JobStatus.Failed);
		execution.Job.Attempts.Should().Be(1);
		execution.Job.ErrorMessage.Should().NotBeNullOrWhiteSpace();
		return execution;
	}

	public static LrtExecutionResult<TState> ShouldBeInterrupted<TState>(this LrtExecutionResult<TState> execution)
		where TState : class
	{
		execution.Raw.ShouldBeInterrupted();
		return execution;
	}
}
