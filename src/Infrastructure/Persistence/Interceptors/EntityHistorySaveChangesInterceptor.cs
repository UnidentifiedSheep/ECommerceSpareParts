using Domain.CommonEntities.History;
using Domain.CommonEnums;
using Domain.Interfaces;
using Domain.Keys;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Persistence.History;
using Persistence.Interfaces;

namespace Persistence.Interceptors;

public sealed class EntityHistorySaveChangesInterceptor(
	IEntityHistoryRegistry registry,
	IEntityHistoryWriter writer) : SaveChangesInterceptor
{
	private static readonly HashSet<string> AuditableProperties =
	[
		nameof(IAuditable.CreatedAt),
		nameof(IAuditable.UpdatedAt),
		nameof(IAuditable.WhoCreated),
		nameof(IAuditable.WhoUpdated)
	];

	private List<PendingHistory>? _pending;

	public override InterceptionResult<int> SavingChanges(
		DbContextEventData eventData,
		InterceptionResult<int> result)
		=> throw new NotSupportedException("Use SaveChangesAsync instead of SaveChanges.");

	public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
		DbContextEventData eventData,
		InterceptionResult<int> result,
		CancellationToken cancellationToken = default)
	{
		_pending = null;
		if (eventData.Context is not { } context)
			return ValueTask.FromResult(result);

		var pending = Collect(context);
		if (pending.Count == 0)
			return ValueTask.FromResult(result);

		if (context.Database.CurrentTransaction is null)
			throw new InvalidOperationException(
				$"Entity history requires an explicit transaction. Changed: {string.Join(", ", pending.Select(x => x.Options.EntityType).Distinct())}.");

		_pending = pending;
		return ValueTask.FromResult(result);
	}

	public override async ValueTask<int> SavedChangesAsync(
		SaveChangesCompletedEventData eventData,
		int result,
		CancellationToken cancellationToken = default)
	{
		var pending = _pending;
		_pending = null;
		if (pending is null)
			return result;

		await writer.WriteAsync(pending.Select(item => item.ToEntry()).ToArray(), cancellationToken);
		return result;
	}

	public override void SaveChangesFailed(DbContextErrorEventData eventData) => _pending = null;

	public override Task SaveChangesFailedAsync(
		DbContextErrorEventData eventData,
		CancellationToken cancellationToken = default)
	{
		_pending = null;
		return Task.CompletedTask;
	}

	private List<PendingHistory> Collect(DbContext context)
	{
		context.ChangeTracker.DetectChanges();
		var pending = new List<PendingHistory>();

		foreach (var entry in context.ChangeTracker.Entries())
		{
			if (entry.State == EntityState.Detached || !registry.TryGet(entry.Metadata.ClrType, out var options))
				continue;

			var reasons = entry.Entity is IHasHistoryReasons source ? source.FlushHistoryReasons() : [];
			EntityHistoryOperation? operation = entry.State switch
			{
				EntityState.Added => EntityHistoryOperation.Create,
				EntityState.Modified => EntityHistoryOperation.Update,
				EntityState.Deleted => EntityHistoryOperation.Delete,
				EntityState.Unchanged when reasons.Count > 0 => EntityHistoryOperation.Update,
				_ => null
			};
			if (operation is null)
				continue;

			var changes = CollectChanges(entry, options, operation.Value);
			if (operation == EntityHistoryOperation.Update && changes.Count == 0 && reasons.Count == 0)
				continue;

			pending.Add(new PendingHistory(entry, options, operation.Value, changes, reasons));
		}

		return pending;
	}

	private static Dictionary<string, EntityPropertyChange> CollectChanges(
		EntityEntry entry,
		EntityHistoryTypeOptions options,
		EntityHistoryOperation operation)
	{
		var auditable = entry.Entity is IAuditable;
		var changes = new Dictionary<string, EntityPropertyChange>();

		foreach (var property in entry.Properties)
		{
			var metadata = property.Metadata;
			if (metadata.IsShadowProperty() ||
				metadata.IsPrimaryKey() ||
				metadata.IsConcurrencyToken ||
				options.IgnoredProperties.Contains(metadata.Name) ||
				auditable && AuditableProperties.Contains(metadata.Name))
				continue;

			EntityPropertyChange? change = operation switch
			{
				EntityHistoryOperation.Create => new EntityPropertyChange(null, property.CurrentValue),
				EntityHistoryOperation.Delete => new EntityPropertyChange(property.OriginalValue, null),
				_ when property.IsModified &&
						!metadata.GetValueComparer().Equals(property.OriginalValue, property.CurrentValue)
					=> new EntityPropertyChange(property.OriginalValue, property.CurrentValue),
				_ => null
			};

			if (change is not null)
				changes[EntityHistorySerializer.PropertyName(metadata.Name)] = change;
		}

		return changes;
	}

	private sealed class PendingHistory(
		EntityEntry entry,
		EntityHistoryTypeOptions options,
		EntityHistoryOperation operation,
		IReadOnlyDictionary<string, EntityPropertyChange> changes,
		IReadOnlyCollection<EntityHistoryReason> reasons)
	{
		private readonly string? _entityKey = operation == EntityHistoryOperation.Create ? null : FormatKey(entry);

		private readonly string? _aggregateKey = operation == EntityHistoryOperation.Create
			? null
			: FormatAggregateKey(entry, options);

		public EntityHistoryTypeOptions Options => options;

		public EntityHistoryEntry ToEntry()
			=> new(
				options.EntityType,
				_entityKey ?? FormatKey(entry),
				options.AggregateType,
				_aggregateKey ?? FormatAggregateKey(entry, options),
				operation,
				changes,
				reasons);

		private static string FormatKey(EntityEntry entry)
		{
			var key = entry.Metadata.FindPrimaryKey()
				?? throw new InvalidOperationException(
					$"Entity history requires a primary key on {entry.Metadata.ClrType.Name}.");

			return EntityKey.FormatValues(key.Properties.Select(property => GetValue(entry, property.Name)).ToArray());
		}

		private static string FormatAggregateKey(EntityEntry entry, EntityHistoryTypeOptions options)
			=> options.AggregateKeyPath is { } path
				? EntityKey.FormatValues([GetValue(entry, path)])
				: FormatKey(entry);

		private static object GetValue(EntityEntry entry, IReadOnlyList<string> path)
		{
			var current = entry;
			for (var i = 0; i < path.Count - 1; i++)
			{
				var reference = current.Reference(path[i]);
				current = reference.TargetEntry
					?? FindPrincipal(current, reference)
					?? throw new InvalidOperationException(
						$"Entity history aggregate reference {entry.Metadata.ClrType.Name}.{path[i]} is not loaded.");
			}

			return GetValue(current, path[^1]);
		}

		private static EntityEntry? FindPrincipal(EntityEntry dependent, ReferenceEntry reference)
		{
			if (reference.Metadata is not INavigation { IsOnDependent: true } navigation)
				return null;

			var foreignKey = navigation.ForeignKey;
			var values = foreignKey.Properties
				.Select(property => dependent.State == EntityState.Deleted
					? dependent.Property(property.Name).OriginalValue
					: dependent.Property(property.Name).CurrentValue)
				.ToArray();
			if (values.Any(value => value is null) || !foreignKey.PrincipalKey.IsPrimaryKey())
				return null;

			var principal = dependent.Context.Find(foreignKey.PrincipalEntityType.ClrType, values);
			return principal is null ? null : dependent.Context.Entry(principal);
		}

		private static object GetValue(EntityEntry entry, string property)
		{
			var propertyEntry = entry.Property(property);
			var value = entry.State == EntityState.Deleted ? propertyEntry.OriginalValue : propertyEntry.CurrentValue;
			return value ?? throw new InvalidOperationException(
				$"Entity history key {entry.Metadata.ClrType.Name}.{property} has no value.");
		}
	}
}
