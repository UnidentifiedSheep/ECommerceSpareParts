using Domain.Interfaces;
using Domain.Keys;
using Locan.Core.Interfaces;
using Main.Entities.History;
using Main.Modules.History.Persistence.Builders;
using Main.Modules.History.Persistence.Scope;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Security.Core.Interfaces;

namespace Main.Modules.History.Persistence.Interceptors;

internal sealed class HistorySaveChangesInterceptor(
	EntityHistoryRegistry registry,
	HistoryScope scope,
	TimeProvider timeProvider,
	IUserContext userContext) : SaveChangesInterceptor
{
	private readonly Stack<List<PendingChange>> _pending = new();

	public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
	{
		CollectAsync(eventData.Context!, CancellationToken.None).GetAwaiter().GetResult();
		return result;
	}

	public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
		DbContextEventData eventData,
		InterceptionResult<int> result,
		CancellationToken cancellationToken = default)
	{
		await CollectAsync(eventData.Context!, cancellationToken);
		return result;
	}

	public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
	{
		RecordAsync(eventData.Context!, CancellationToken.None).GetAwaiter().GetResult();
		return result;
	}

	public override async ValueTask<int> SavedChangesAsync(
		SaveChangesCompletedEventData eventData,
		int result,
		CancellationToken cancellationToken = default)
	{
		await RecordAsync(eventData.Context!, cancellationToken);
		return result;
	}

	public override void SaveChangesFailed(DbContextErrorEventData eventData) => Discard();

	public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
	{
		Discard();
		return Task.CompletedTask;
	}

	private async Task CollectAsync(DbContext context, CancellationToken cancellationToken)
	{
		var pending = new List<PendingChange>();
		_pending.Push(pending);

		context.ChangeTracker.DetectChanges();
		foreach (var entry in context.ChangeTracker.Entries().ToList())
		{
			var reasons = entry.Entity is IHasHistoryReasons owner ? owner.FlushHistoryReasons() : [];
			if (!registry.TryGet(entry.Metadata.ClrType, out var options))
			{
				if (reasons.Count > 0)
					throw new InvalidOperationException(
						$"History reasons were added to '{entry.Metadata.ClrType.Name}', which has no history configuration.");
				continue;
			}

			if (Operation(entry.State, reasons) is not { } operation ||
				options.Snapshot(entry, operation, reasons.ToArray()) is not { } data)
				continue;

			var change = new PendingChange(entry, options, operation, data);
			if (operation != EntityChangeOperation.Create)
				await ResolveReferencesAsync(context, change, cancellationToken);
			pending.Add(change);
		}

		if (pending.Count > 0 && context.Database.CurrentTransaction is null)
		{
			_pending.Pop();
			throw new InvalidOperationException("Entity history requires an active transaction.");
		}
	}

	private async Task RecordAsync(DbContext context, CancellationToken cancellationToken)
	{
		if (!_pending.TryPop(out var pending) || pending.Count == 0)
			return;

		var changeSet = scope.GetOrStart(timeProvider.GetUtcNow().UtcDateTime, userContext.UserIdOrNull);
		foreach (var change in pending)
		{
			if (change.Entity is null)
				await ResolveReferencesAsync(context, change, cancellationToken);
			changeSet.Record(change.Entity!, change.Aggregate!, change.Operation, change.Data);
		}
	}

	private void Discard() => _pending.TryPop(out _);

	private static EntityChangeOperation? Operation(EntityState state, IReadOnlyCollection<ILocalizableMessage> reasons)
		=> state switch
		{
			EntityState.Added => EntityChangeOperation.Create,
			EntityState.Modified => EntityChangeOperation.Update,
			EntityState.Deleted => EntityChangeOperation.Delete,
			EntityState.Unchanged when reasons.Count > 0 => EntityChangeOperation.Update,
			_ => null
		};

	private static async Task ResolveReferencesAsync(DbContext context, PendingChange change, CancellationToken cancellationToken)
	{
		change.Entity = EntityReference.For(change.Options.EntityType, ((IEntity)change.Entry.Entity).GetId());
		change.Aggregate = change.Options.AggregateKeyPath is { } path
			? EntityReference.For(change.Options.AggregateType, await ReadPathAsync(context, change.Entry, path, cancellationToken))
			: change.Entity;
	}

	private static async Task<object?> ReadPathAsync(
		DbContext context,
		EntityEntry entry,
		IReadOnlyList<string> path,
		CancellationToken cancellationToken)
	{
		var current = entry;
		for (var i = 0; i < path.Count - 1; i++)
		{
			var navigation = current.Navigation(path[i]);
			var target = navigation.CurrentValue ?? await FindPrincipalAsync(context, current, navigation.Metadata, cancellationToken);
			if (target is null)
				return null;
			current = context.Entry(target);
		}

		var property = current.Property(path[^1]);
		return current.State == EntityState.Deleted ? property.OriginalValue : property.CurrentValue;
	}

	private static async Task<object?> FindPrincipalAsync(
		DbContext context,
		EntityEntry dependent,
		INavigationBase navigation,
		CancellationToken cancellationToken)
	{
		if (navigation is not INavigation { IsOnDependent: true } reference)
			throw new InvalidOperationException($"History aggregate path must go through dependent references, '{navigation.Name}' is not.");

		var keys = reference.ForeignKey.Properties
			.Select(property => dependent.Property(property.Name).OriginalValue)
			.ToArray();
		return keys.Any(key => key is null)
			? null
			: await context.FindAsync(reference.ForeignKey.PrincipalEntityType.ClrType, keys, cancellationToken);
	}

	private sealed class PendingChange(
		EntityEntry entry,
		EntityHistoryOptions options,
		EntityChangeOperation operation,
		EntityChangeData data)
	{
		public EntityEntry Entry { get; } = entry;
		public EntityHistoryOptions Options { get; } = options;
		// ReSharper disable once MemberHidesStaticFromOuterClass
		public EntityChangeOperation Operation { get; } = operation;
		public EntityChangeData Data { get; } = data;
		public EntityReference? Entity { get; set; }
		public EntityReference? Aggregate { get; set; }
	}
}
