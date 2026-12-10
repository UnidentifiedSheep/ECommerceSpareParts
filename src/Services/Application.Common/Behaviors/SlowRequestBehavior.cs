using System.Diagnostics;
using Application.Common.Interfaces.Cqrs;
using Application.Common.Models.Options;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Common.Behaviors;

public sealed class SlowRequestBehavior<TRequest, TResponse>(
	IOptions<SlowRequestOptions> options,
	ILogger<SlowRequestBehavior<TRequest, TResponse>> logger)
	: IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest<TResponse> where TResponse : notnull
{
	private static readonly string RequestName = typeof(TRequest).Name;

	// ReSharper disable once StaticMemberInGenericType
	private static readonly bool IsQuery = typeof(TRequest).IsAssignableTo(typeof(IQuery<TResponse>));

	public async Task<TResponse> Handle(
		TRequest request,
		RequestHandlerDelegate<TResponse> next,
		CancellationToken cancellationToken)
	{
		var startedAt = Stopwatch.GetTimestamp();
		try
		{
			return await next(cancellationToken);
		}
		finally
		{
			var elapsed = Stopwatch.GetElapsedTime(startedAt);
			if (elapsed >= options.Value.Threshold)
				LogSlowRequest(request, elapsed);
		}
	}

	private void LogSlowRequest(TRequest request, TimeSpan elapsed)
	{
		var durationMs = (long)elapsed.TotalMilliseconds;
		if (IsQuery)
			logger.LogWarning("Slow request {RequestName} took {DurationMs} ms: {@Request}", RequestName, durationMs, request);
		else
			logger.LogWarning("Slow request {RequestName} took {DurationMs} ms", RequestName, durationMs);
	}
}
