using System.Linq.Expressions;
using Domain.Interfaces;
using Domain.Keys;
using Main.Entities.History;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Persistence.Static;
using Microsoft.EntityFrameworkCore;
using Persistence.Context;

namespace Main.Modules.History.Persistence.Readers;

internal sealed class EntityHistoryQuery(UnifiedDbContext context, HistoryFieldsReader fields) : IEntityHistoryQuery
{
	public IEntityHistoryFilter ForAggregate<TAggregate, TKey>(TKey key)
		where TAggregate : IEntity<TKey>
		where TKey : notnull
		=> new EntityHistoryFilter(context, fields, ByAggregate(EntityReference.For<TAggregate, TKey>(key)));

	public IEntityHistoryFilter ForEntity<TEntity, TKey>(TKey key)
		where TEntity : IEntity<TKey>
		where TKey : notnull
		=> new EntityHistoryFilter(context, fields, ByEntity(EntityReference.For<TEntity, TKey>(key)));

	private static Expression<Func<EntityChange, bool>> ByAggregate(EntityReference aggregate)
	{
		var type = aggregate.Type;
		var key = aggregate.Key;
		return change => EF.Property<string>(change, EntityChangeFields.AggregateType) == type &&
			EF.Property<string>(change, EntityChangeFields.AggregateKey) == key;
	}

	private static Expression<Func<EntityChange, bool>> ByEntity(EntityReference entity)
	{
		var type = entity.Type;
		var key = entity.Key;
		return change => EF.Property<string>(change, EntityChangeFields.EntityType) == type &&
			EF.Property<string>(change, EntityChangeFields.EntityKey) == key;
	}
}
