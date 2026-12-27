using Application.Common.Interfaces.Settings;
using Contracts.Settings;
using FluentAssertions;
using Main.Entities.MarketSources.Settings.MarketSource;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tests.Stubs;
using Tests.TestContainers.Combined;

namespace Tests.Platform;

public sealed class SettingsServicePersistenceTests(CombinedContainerFixture fixture)
	: IntegrationTest(fixture)
{
	private ISettingsService SettingsService => Scope.ServiceProvider.GetRequiredService<ISettingsService>();

	private MessageBrokerStub MessageBroker
		=> (MessageBrokerStub)Scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

	private List<SettingUpdatedEvent> TmtrEvents
		=> MessageBroker
			.PublishedMessagesOfType<SettingUpdatedEvent>()
			.Where(item => item.Key == TmtrSupplierSetting.SettingName)
			.ToList();

	[Fact]
	public async Task SetSetting_MissingSetting_InsertsItAndRefreshesCache()
	{
		var setting = Create(10);
		await SettingsService.GetOrDefault<TmtrSupplierSetting>(CancellationToken);

		await SettingsService.SetSetting(setting, CancellationToken);

		var persisted =
			await Context.Set<TmtrSupplierSetting>().AsNoTracking().SingleAsync(CancellationToken);
		persisted.Data.BaseUrl.Should().Be(Url(10));
		(await ReadUrlAsync()).Should().Be(Url(10));
		AssertPublishedEvent(Create(10).Json);
	}

	[Fact]
	public async Task SetSetting_ConcurrentInsertOfMissingSetting_DoesNotFailOnDuplicateKey()
	{
		var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
		var tasks = Enumerable.Range(1, 8)
			.Select(async index =>
			{
				await using var scope = Sp.CreateAsyncScope();
				var service = scope.ServiceProvider.GetRequiredService<ISettingsService>();
				await start.Task;
				await service.SetSetting(Create(index), CancellationToken);
			})
			.ToList();

		start.SetResult();
		await Task.WhenAll(tasks);

		(await Context.Set<TmtrSupplierSetting>().AsNoTracking().CountAsync(CancellationToken))
			.Should()
			.Be(1);
	}

	[Fact]
	public async Task SetSetting_ExistingSetting_UpdatesWithoutDuplicateAndRefreshesCache()
	{
		await AddAsync(10);
		Context.ChangeTracker.Clear();
		var replacement = Create(20);
		(await ReadUrlAsync()).Should().Be(Url(10));

		await SettingsService.SetSetting(replacement, CancellationToken);

		var persisted =
			await Context.Set<TmtrSupplierSetting>().AsNoTracking().SingleAsync(CancellationToken);
		persisted.Data.BaseUrl.Should().Be(Url(20));
		(await ReadUrlAsync()).Should().Be(Url(20));
		AssertPublishedEvent(Create(20).Json);
	}

	[Fact]
	public async Task GetOrDefault_PersistedSetting_ReturnsCachedValueUntilInvalidated()
	{
		await AddAsync(40);
		Context.ChangeTracker.Clear();
		(await ReadUrlAsync()).Should().Be(Url(40));
		await UpdateInDatabaseAsync(50);

		(await ReadUrlAsync()).Should().Be(Url(40));
		await SettingsService.InvalidateAsync(CancellationToken);
		(await ReadUrlAsync()).Should().Be(Url(50));

		TmtrEvents.Should().BeEmpty();
	}

	[Fact]
	public async Task GetOrDefault_MissingSetting_ReturnsDefaultWithoutSaving()
	{
		var result = await SettingsService.GetOrDefault<TmtrSupplierSetting>(CancellationToken);

		result.Data.Should().Be(TmtrSupplierSetting.Default.Data);
		(await Context.Set<TmtrSupplierSetting>().CountAsync(CancellationToken)).Should().Be(0);
		TmtrEvents.Should().BeEmpty();
	}

	[Fact]
	public async Task GetOrDefault_DifferentSettingsInParallelInOneScope_DoesNotFail()
	{
		await AddAsync(40);
		Context.ChangeTracker.Clear();

		for (var i = 0; i < 20; i++)
		{
			await SettingsService.InvalidateAsync(CancellationToken);

			var tmtr = SettingsService.GetOrDefault<TmtrSupplierSetting>(CancellationToken);
			var armtek = SettingsService.GetOrDefault<ArmtekSupplierSetting>(CancellationToken);
			var favorit = SettingsService.GetOrDefault<FavoritSupplierSetting>(CancellationToken);
			await Task.WhenAll(tmtr, armtek, favorit);

			(await tmtr).Data.BaseUrl.Should().Be(Url(40));
			(await armtek).Data.IsEnabled.Should().BeFalse();
			(await favorit).Data.IsEnabled.Should().BeFalse();
		}
	}

	[Fact]
	public async Task GetFromDatabaseOrDefault_BypassesCachedAndTrackedValues()
	{
		var tracked = await AddAsync(10);
		await ReadUrlAsync();
		await UpdateInDatabaseAsync(20);

		var result = await SettingsService.GetFromDatabaseOrDefault<TmtrSupplierSetting>(CancellationToken);

		result.Data.BaseUrl.Should().Be(Url(20));
		tracked.Data.BaseUrl.Should().Be(Url(10));
		(await ReadUrlAsync()).Should().Be(Url(10));
		TmtrEvents.Should().BeEmpty();
	}

	[Fact]
	public async Task GetFromDatabaseOrDefault_MissingSetting_ReturnsDefaultWithoutSaving()
	{
		var result = await SettingsService.GetFromDatabaseOrDefault<TmtrSupplierSetting>(CancellationToken);

		result.Data.Should().Be(TmtrSupplierSetting.Default.Data);
		(await Context.Set<TmtrSupplierSetting>().CountAsync(CancellationToken)).Should().Be(0);
		TmtrEvents.Should().BeEmpty();
	}

	private async Task<string?> ReadUrlAsync()
		=> (await SettingsService.GetOrDefault<TmtrSupplierSetting>(CancellationToken)).Data.BaseUrl;

	private Task UpdateInDatabaseAsync(int value)
	{
		var json = Create(value).Json;
		return Context.Set<TmtrSupplierSetting>()
			.ExecuteUpdateAsync(
				update => update.SetProperty(x => x.Json, json),
				CancellationToken);
	}

	private static string Url(int value) => $"https://app-{value}.example";

	private static TmtrSupplierSetting Create(int value)
		=> new(new TmtrSupplierSettingData { BaseUrl = Url(value) });

	private async Task<TmtrSupplierSetting> AddAsync(int value)
	{
		var setting = Create(value);
		await Context.AddAsync(setting, CancellationToken);
		await Context.SaveChangesAsync(CancellationToken);
		return setting;
	}

	private void AssertPublishedEvent(string expectedJson)
	{
		var @event = TmtrEvents
			.Should()
			.ContainSingle()
			.Which;
		@event.Key.Should().Be(TmtrSupplierSetting.SettingName);
		@event.Value.Should().Be(expectedJson);
		@event.ChangedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(2));
	}
}
