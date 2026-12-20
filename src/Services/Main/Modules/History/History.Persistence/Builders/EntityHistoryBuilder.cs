using System.Linq.Expressions;
using Domain.Keys;
using Main.Entities.History;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;

namespace Main.Modules.History.Persistence.Builders;

internal sealed class EntityHistoryBuilder<TEntity, THistory> : IEntityHistoryBuilder<TEntity, THistory>
	where TEntity : class
	where THistory : class, IHistoryModel, new()
{
	private readonly List<HistoryFieldDefinition> _fields = [];

	public Type? AggregateType { get; private set; }
	public IReadOnlyList<string>? AggregateKeyPath { get; private set; }
	public IReadOnlyList<HistoryFieldDefinition> Fields => _fields;

	public IEntityHistoryBuilder<TEntity, THistory> BelongsTo<TAggregate>(Expression<Func<TEntity, object?>> keySelector)
		where TAggregate : class
	{
		ArgumentNullException.ThrowIfNull(keySelector);
		if (AggregateType is not null)
			throw new InvalidOperationException($"Aggregate of '{typeof(TEntity).Name}' is already configured.");

		AggregateType = typeof(TAggregate);
		AggregateKeyPath = MemberPath(keySelector.Body);
		return this;
	}

	public IEntityHistoryBuilder<TEntity, THistory> Track<TValue>(
		Expression<Func<THistory, Diff<TValue>?>> target,
		Expression<Func<TEntity, TValue>> source)
		=> Add(target, source, typeof(TValue), true);

	public IEntityHistoryBuilder<TEntity, THistory> Describe<TValue>(
		Expression<Func<THistory, TValue>> target,
		Expression<Func<TEntity, TValue>> source)
		=> Add(target, source, typeof(TValue), false);

	public EntityHistoryOptions Build()
	{
		var fields = _fields.Select(CompileField).ToArray();
		return new EntityHistoryOptions
		{
			EntityType = typeof(TEntity),
			EntityName = EntityReference.NameOf(typeof(TEntity)),
			HistoryType = typeof(THistory),
			ReadFields = json => EntityChangeData.ReadFields<THistory>(json),
			AggregateType = AggregateType ?? typeof(TEntity),
			AggregateKeyPath = AggregateKeyPath,
			Snapshot = (entry, operation, reasons) =>
			{
				var history = new THistory();
				var changed = false;
				foreach (var field in fields)
					changed |= field.Apply(history, entry, operation);

				return changed || reasons.Count > 0 || operation != EntityChangeOperation.Update
					? EntityChangeData.Create(history, reasons)
					: null;
			}
		};
	}

	private static IHistoryField<THistory> CompileField(HistoryFieldDefinition definition)
	{
		var member = (MemberExpression)Unwrap(definition.Target.Body);
		var history = definition.Target.Parameters[0];
		var value = Expression.Parameter(member.Type, "value");
		var setter = Expression.Lambda(
				typeof(Action<,>).MakeGenericType(typeof(THistory), member.Type),
				Expression.Assign(member, value),
				history,
				value)
			.Compile();
		var fieldType = definition.IsTracked
			? typeof(TrackedHistoryField<,>).MakeGenericType(typeof(THistory), definition.ValueType)
			: typeof(DescribedHistoryField<,>).MakeGenericType(typeof(THistory), definition.ValueType);
		return (IHistoryField<THistory>)Activator.CreateInstance(fieldType, definition.SourceProperty, setter)!;
	}

	private IEntityHistoryBuilder<TEntity, THistory> Add(
		LambdaExpression target,
		LambdaExpression source,
		Type valueType,
		bool isTracked)
	{
		ArgumentNullException.ThrowIfNull(target);
		ArgumentNullException.ThrowIfNull(source);

		var targetProperty = SingleProperty(target.Body);
		if (_fields.Any(field => SingleProperty(field.Target.Body) == targetProperty))
			throw new InvalidOperationException($"History field '{targetProperty}' is already configured.");

		_fields.Add(
			new HistoryFieldDefinition
			{
				Target = target,
				SourceProperty = SingleProperty(source.Body),
				ValueType = valueType,
				IsTracked = isTracked
			});
		return this;
	}

	private static string SingleProperty(Expression expression)
	{
		var path = MemberPath(expression);
		return path.Count == 1
			? path[0]
			: throw new ArgumentException($"Expression '{expression}' must select a single property.");
	}

	private static IReadOnlyList<string> MemberPath(Expression expression)
	{
		var path = new List<string>();
		var current = Unwrap(expression);
		while (current is MemberExpression member)
		{
			path.Insert(0, member.Member.Name);
			current = member.Expression is null ? null : Unwrap(member.Expression);
		}

		return current is ParameterExpression && path.Count > 0
			? path
			: throw new ArgumentException($"Expression '{expression}' must be a property path.");
	}

	private static Expression Unwrap(Expression expression)
		=> expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unary
			? unary.Operand
			: expression;
}
