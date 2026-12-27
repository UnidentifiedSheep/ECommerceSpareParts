using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Integrations.Common;

public static class ResilenceExtensions
{
	public static IHttpStandardResiliencePipelineBuilder AddDefaultResilenceHandler(
		this IHttpClientBuilder clientBuilder)
		=> clientBuilder.AddStandardResilienceHandler(options =>
		{
			options.Retry.MaxRetryAttempts = 3;
			options.Retry.Delay = TimeSpan.FromMilliseconds(500);

			options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);
			options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(5);

			options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
			options.CircuitBreaker.FailureRatio = 0.5;
			options.CircuitBreaker.MinimumThroughput = 10;
		});

	public static IHttpStandardResiliencePipelineBuilder AddWebsiteResilenceHandler(
		this IHttpClientBuilder clientBuilder)
		=> clientBuilder.AddStandardResilienceHandler(options =>
		{
			options.Retry.MaxRetryAttempts = 1;
			options.Retry.Delay = TimeSpan.FromSeconds(2);
			options.Retry.ShouldHandle = args => ValueTask.FromResult(
				args.Outcome.Result?.StatusCode != HttpStatusCode.TooManyRequests &&
				HttpClientResiliencePredicates.IsTransient(args.Outcome));

			options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);
			options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);

			options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
			options.CircuitBreaker.FailureRatio = 0.5;
			options.CircuitBreaker.MinimumThroughput = 10;
		});
}
