using System.Linq.Expressions;
using Domain.Interfaces;
using Domain.Keys;
using Locan.Core.Interfaces;
using Main.Entities.History;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.History.Persistence.Static;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;
// ReSharper disable EntityFramework.ClientSideDbFunctionCall

namespace Main.Modules.History.Persistence.Readers;

internal sealed class EntityHistoryFilter : IEntityHistoryFilter
{
	private readonly UnifiedDbContext _context;
	private readonly HistoryFieldsReader _fields;
	private readonly List<Expression<Func<EntityChange, bool>>> _changeFilters = [];
	private readonly List<Expression<Func<ChangeSet, bool>>> _changeSetFilters = [];
	private readonly List<string> _entityTypes = [];

	public EntityHistoryFilter(UnifiedDbContext context, HistoryFieldsReader fields, Expression<Func<EntityChange, bool>> target)
	{
		_context = context;
		_fields = fields;
		_changeFilters.Add(target);
	}

	public IEntityHistoryFilter OfEntity<TEntity>()
		where TEntity : IEntity
	{
		if (_entityTypes.Count == 0)
		{
			var types = _entityTypes;
			_changeFilters.Add(change => types.Contains(EF.Property<string>(change, EntityChangeFields.EntityType)));
		}

		_entityTypes.Add(EntityReference.NameOf(typeof(TEntity)));
		return this;
	}

	public IEntityHistoryFilter OfOperation(params HistoryOperation[] operations)
	{
		var values = operations.Select(operation => (EntityChangeOperation)operation).ToArray();
		_changeFilters.Add(change => values.Contains(change.Operation));
		return this;
	}

	public IEntityHistoryFilter Between(DateTime? from, DateTime? to)
	{
		if (from is { } start)
			_changeSetFilters.Add(changeSet => changeSet.OccurredAt >= start);
		if (to is { } end)
			_changeSetFilters.Add(changeSet => changeSet.OccurredAt <= end);
		return this;
	}

	public IEntityHistoryFilter ByActor(Guid actorId)
	{
		_changeSetFilters.Add(changeSet => changeSet.ActorId == actorId);
		return this;
	}

	public IQueryable<HistoryChangeSetReadModel> ChangeSets()
	{
		var matches = Combine(_changeFilters);
		return ChangeSetQuery()
			.Where(changeSet => changeSet.Changes.AsQueryable().Any(matches))
			.OrderByDescending(changeSet => changeSet.Id)
			.Select(changeSet => new HistoryChangeSetReadModel
			{
				Id = changeSet.Id,
				OccurredAt = changeSet.OccurredAt,
				ActorId = changeSet.ActorId,
				Entries = changeSet.Changes.AsQueryable()
					.Where(matches)
					.OrderBy(change => change.Id)
					.Select(change => new HistoryEntryReadModel
					{
						Id = change.Id,
						ChangeSetId = change.ChangeSetId,
						OccurredAt = changeSet.OccurredAt,
						ActorId = changeSet.ActorId,
						Entity = EntityReference.Restore(
							EF.Property<string>(change, EntityChangeFields.EntityType),
							EF.Property<string>(change, EntityChangeFields.EntityKey)),
						Operation = ToReadOperation(change.Operation),
						Fields = _fields.Read(EF.Property<string>(change, EntityChangeFields.EntityType), change.Data),
						Reasons = ToReasons(change.Data)
					})
					.ToList()
			});
	}

	public IQueryable<HistoryEntryReadModel> Entries()
		=> _changeFilters
			.Aggregate(_context.Set<EntityChange>().AsNoTracking(), (query, filter) => query.Where(filter))
			.Join(
				ChangeSetQuery(),
				change => change.ChangeSetId,
				changeSet => changeSet.Id,
				(change, changeSet) => new HistoryEntryReadModel
				{
					Id = change.Id,
					ChangeSetId = change.ChangeSetId,
					OccurredAt = changeSet.OccurredAt,
					ActorId = changeSet.ActorId,
					Entity = EntityReference.Restore(
						EF.Property<string>(change, EntityChangeFields.EntityType),
						EF.Property<string>(change, EntityChangeFields.EntityKey)),
					Operation = ToReadOperation(change.Operation),
					Fields = _fields.Read(EF.Property<string>(change, EntityChangeFields.EntityType), change.Data),
						Reasons = ToReasons(change.Data)
				})
			.OrderByDescending(entry => entry.ChangeSetId)
			.ThenBy(entry => entry.Id);

	private static IReadOnlyList<ILocalizableMessage> ToReasons(EntityChangeData data) => data.Reasons;

	private static HistoryOperation ToReadOperation(EntityChangeOperation operation) => (HistoryOperation)operation;

	private IQueryable<ChangeSet> ChangeSetQuery()
		=> _changeSetFilters.Aggregate(
			_context.Set<ChangeSet>().AsNoTracking(),
			(query, filter) => query.Where(filter));

	private static Expression<Func<EntityChange, bool>> Combine(IReadOnlyList<Expression<Func<EntityChange, bool>>> filters)
	{
		var parameter = Expression.Parameter(typeof(EntityChange), "change");
		var body = filters
			.Select(filter => new ParameterReplacer(filter.Parameters[0], parameter).Visit(filter.Body))
			.Aggregate(Expression.AndAlso);
		return Expression.Lambda<Func<EntityChange, bool>>(body, parameter);
	}

	private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
	{
		protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
	}
}
