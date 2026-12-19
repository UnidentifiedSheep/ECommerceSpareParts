using System.Linq.Expressions;
using Domain.CommonEntities.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Persistence.History;

public sealed class EntityHistoryBuilder<TEntity, THistory>
	where TEntity : class
	where THistory : class, new()
{
	private readonly List<IHistoryField> _fields = [];
	private IReadOnlyList<string>? _aggregateKeyPath;
	private string? _aggregateType;

	public EntityHistoryBuilder<TEntity, THistory> BelongsTo<TAggregate>(
		Expression<Func<TEntity, object?>> aggregateKey)
	{
		_aggregateType = typeof(TAggregate).Name;
		_aggregateKeyPath = MemberPath(aggregateKey.Body);
		return this;
	}

	public EntityHistoryBuilder<TEntity, THistory> Track<TValue>(
		Expression<Func<THistory, Diff<TValue>?>> target,
		Expression<Func<TEntity, TValue>> source)
	{
		_fields.Add(new TrackedField<TValue>(PropertyName(source), Setter(target)));
		return this;
	}

	public EntityHistoryBuilder<TEntity, THistory> Context<TValue>(
		Expression<Func<THistory, TValue>> target,
		Expression<Func<TEntity, TValue>> source)
	{
		_fields.Add(new ContextField<TValue>(PropertyName(source), Setter(target)));
		return this;
	}

	internal EntityHistoryTypeOptions Build()
		=> new(
			typeof(TEntity),
			typeof(TEntity).Name,
			_aggregateType ?? typeof(TEntity).Name,
			_aggregateKeyPath,
			typeof(THistory),
			Snapshot);

	private EntityHistorySnapshot Snapshot(EntityEntry entry)
	{
		var history = new THistory();
		var changed = false;
		foreach (var field in _fields)
			changed |= field.Apply(history, entry);

		return new EntityHistorySnapshot(history, changed);
	}

	private static string PropertyName<TValue>(Expression<Func<TEntity, TValue>> selector)
	{
		var path = MemberPath(selector.Body);
		return path.Count == 1
			? path[0]
			: throw new ArgumentException("History field must point to a scalar property of the entity.", nameof(selector));
	}

	private static IReadOnlyList<string> MemberPath(Expression body)
	{
		if (body is UnaryExpression { NodeType: ExpressionType.Convert } convert)
			body = convert.Operand;

		var path = new List<string>();
		while (body is MemberExpression member)
		{
			path.Insert(0, member.Member.Name);
			body = member.Expression!;
		}

		return body is ParameterExpression && path.Count > 0
			? path
			: throw new ArgumentException("Expression must point to a property of the entity or of its references.");
	}

	private static Action<THistory, TValue> Setter<TValue>(Expression<Func<THistory, TValue>> target)
	{
		if (target.Body is not MemberExpression { Expression: ParameterExpression } member)
			throw new ArgumentException("History target must be a property of the history model.", nameof(target));

		var value = Expression.Parameter(typeof(TValue), "value");
		return Expression.Lambda<Action<THistory, TValue>>(
				Expression.Assign(member, value),
				target.Parameters[0],
				value)
			.Compile();
	}

	private static TValue Read<TValue>(PropertyValues values, string property)
		=> values[property] is { } value ? (TValue)value : default!;

	private interface IHistoryField
	{
		bool Apply(THistory history, EntityEntry entry);
	}

	private sealed class TrackedField<TValue>(string property, Action<THistory, Diff<TValue>?> set) : IHistoryField
	{
		public bool Apply(THistory history, EntityEntry entry)
		{
			var prev = entry.State == EntityState.Added ? default : Read<TValue>(entry.OriginalValues, property);
			var next = entry.State == EntityState.Deleted ? default : Read<TValue>(entry.CurrentValues, property);
			if (EqualityComparer<TValue>.Default.Equals(prev, next))
				return false;

			set(history, new Diff<TValue>(prev!, next!));
			return true;
		}
	}

	private sealed class ContextField<TValue>(string property, Action<THistory, TValue> set) : IHistoryField
	{
		public bool Apply(THistory history, EntityEntry entry)
		{
			var values = entry.State == EntityState.Deleted ? entry.OriginalValues : entry.CurrentValues;
			set(history, Read<TValue>(values, property));
			return false;
		}
	}
}
