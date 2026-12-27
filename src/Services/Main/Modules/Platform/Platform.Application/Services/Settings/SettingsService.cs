using Application.Common.Attributes;
using Application.Common.Extensions;
using Application.Common.Interfaces.Persistence;
using Application.Common.Interfaces.Repositories;
using Application.Common.Interfaces.Settings;
using Domain.CommonEntities;
using Domain.Interfaces;
using Main.Modules.Platform.Application.Static;
using ZiggyCreatures.Caching.Fusion;

namespace Main.Modules.Platform.Application.Services.Settings;

public class SettingsService(
	IRepository<Setting, string> repository,
	IApplicationTransaction transactionService,
	IFusionCache cache) : ISettingsService
{
	private static readonly TransactionalAttribute TransactionSettings = TransactionalAttribute.RetryOnConflict(20, 3);

	private static readonly FusionCacheEntryOptions CacheOptions =
		new FusionCacheEntryOptions(CacheKeys.Settings.Ttl)
			.SetSkipDistributedCache(true, true);

	public async Task SetSetting<T>(T value, CancellationToken cancellationToken = default) where T : Setting
	{
		await transactionService.WithSettingsIfIdle(TransactionSettings)
			.ExecuteAsync(
				async (context, ct) =>
				{
					var criteria = Criteria<Setting>
						.New()
						.Where(x => x.Key == value.Key)
						.ForUpdate()
						.Track()
						.Build();

					var existing = await repository.FirstOrDefaultAsync(criteria, ct);
					existing?.SetData(value.Json);

					if (existing == null)
						await context.UnitOfWork.AddAsync(value, ct);

					await context.UnitOfWork.SaveChangesAsync(ct);
				},
				cancellationToken);

		await InvalidateAsync(CancellationToken.None);
	}

	public async Task<T> GetOrDefault<T>(CancellationToken cancellationToken = default)
		where T : Setting, ISetting<T>
	{
		var settings = await cache.GetOrSetAsync<IReadOnlyDictionary<string, Setting>>(
			CacheKeys.Settings.All,
			LoadAllAsync,
			CacheOptions,
			cancellationToken);

		return ToTypedOrDefault<T>(settings.GetValueOrDefault(T.SettingName));
	}

	public async Task<T> GetFromDatabaseOrDefault<T>(CancellationToken cancellationToken = default)
		where T : Setting, ISetting<T>
	{
		var settingName = T.SettingName;
		var criteria = Criteria<Setting>
			.New()
			.Where(x => x.Key == settingName)
			.Track(false)
			.Build();

		return ToTypedOrDefault<T>(await repository.FirstOrDefaultAsync(criteria, cancellationToken));
	}

	public async Task InvalidateAsync(CancellationToken cancellationToken = default)
		=> await cache.RemoveAsync(CacheKeys.Settings.All, CacheOptions, cancellationToken);

	private async Task<IReadOnlyDictionary<string, Setting>> LoadAllAsync(CancellationToken cancellationToken)
	{
		var settings = await repository.ListAsync(
			Criteria<Setting>.New().Track(false).Build(),
			cancellationToken);

		return settings.ToDictionary(x => x.Key);
	}

	private static T ToTypedOrDefault<T>(Setting? setting) where T : Setting, ISetting<T>
		=> setting switch
		{
			null => T.Default,
			T typed => typed,
			_ => throw new InvalidOperationException(
				$"Setting '{setting.Key}' was materialized as " +
				$"'{setting.GetType().Name}' instead of '{typeof(T).Name}'.")
		};
}
