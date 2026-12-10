using Cache;
using Microsoft.Extensions.Options;
using Persistence;

namespace Api.Common.Extensions;

public static class HealthCheckExtensions
{
	private static readonly string[] HealthCheckTags = ["dependency"];
	private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

	public static IServiceCollection AddPostgresHealthCheck(this IServiceCollection services)
	{
		services
			.AddHealthChecks()
			.AddNpgSql(
				sp => sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString,
				name: "postgres",
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}

	public static IServiceCollection AddRedisHealthCheck(this IServiceCollection services)
	{
		services
			.AddHealthChecks()
			.AddRedis(
				sp => sp.GetRequiredService<IOptions<RedisOptions>>().Value.ConnectionString,
				"redis",
				tags: HealthCheckTags,
				timeout: HealthCheckTimeout);

		return services;
	}
}
