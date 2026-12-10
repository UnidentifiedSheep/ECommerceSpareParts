using Application.Common.Behaviors;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Models.Options;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace Tests.Tests.Behaviors;

public sealed class SlowRequestBehaviorTests
{
	[Fact]
	public async Task Handle_SlowQuery_LogsRequestPayload()
	{
		var logger = new FakeLogger<SlowRequestBehavior<TestQuery, string>>();

		await Behavior(TimeSpan.Zero, logger).Handle(new TestQuery("oil filter"), _ => Task.FromResult("ok"), CancellationToken.None);

		var record = logger.Collector.GetSnapshot().Should().ContainSingle().Subject;
		record.Level.Should().Be(LogLevel.Warning);
		record.Message.Should().StartWith("Slow request TestQuery took").And.Contain("oil filter");
	}

	[Fact]
	public async Task Handle_SlowCommand_DoesNotLogPayload()
	{
		var logger = new FakeLogger<SlowRequestBehavior<TestCommand, Unit>>();

		await Behavior(TimeSpan.Zero, logger)
			.Handle(new TestCommand("secret"), _ => Task.FromResult(Unit.Value), CancellationToken.None);

		var record = logger.Collector.GetSnapshot().Should().ContainSingle().Subject;
		record.Message.Should().StartWith("Slow request TestCommand took").And.NotContain("secret");
	}

	[Fact]
	public async Task Handle_FastRequest_DoesNotLog()
	{
		var logger = new FakeLogger<SlowRequestBehavior<TestQuery, string>>();

		await Behavior(TimeSpan.FromMinutes(1), logger)
			.Handle(new TestQuery("oil filter"), _ => Task.FromResult("ok"), CancellationToken.None);

		logger.Collector.Count.Should().Be(0);
	}

	[Fact]
	public async Task Handle_SlowFailedRequest_LogsAndRethrows()
	{
		var logger = new FakeLogger<SlowRequestBehavior<TestQuery, string>>();

		var action = () => Behavior(TimeSpan.Zero, logger)
			.Handle(new TestQuery("oil filter"), _ => Task.FromException<string>(new InvalidOperationException()), CancellationToken.None);

		await action.Should().ThrowAsync<InvalidOperationException>();
		logger.Collector.Count.Should().Be(1);
	}

	private static SlowRequestBehavior<TRequest, TResponse> Behavior<TRequest, TResponse>(
		TimeSpan threshold,
		FakeLogger<SlowRequestBehavior<TRequest, TResponse>> logger)
		where TRequest : IRequest<TResponse> where TResponse : notnull
		=> new(Options.Create(new SlowRequestOptions { Threshold = threshold }), logger);

	public sealed record TestQuery(string Text) : IQuery<string>;

	public sealed record TestCommand(string Password) : ICommand;
}
