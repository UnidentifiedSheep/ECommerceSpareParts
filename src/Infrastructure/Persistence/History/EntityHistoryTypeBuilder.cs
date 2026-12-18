using System.Linq.Expressions;

namespace Persistence.History;

public sealed class EntityHistoryTypeBuilder<TEntity> where TEntity : class
{
	private readonly HashSet<string> _ignoredProperties = [];
	private string? _aggregateKeyProperty;
	private string? _aggregateType;
	private string _entityType = typeof(TEntity).Name;

	public EntityHistoryTypeBuilder<TEntity> HasName(string entityType)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
		_entityType = entityType;
		return this;
	}

	public EntityHistoryTypeBuilder<TEntity> BelongsTo<TAggregate>(
		Expression<Func<TEntity, object?>> aggregateKey)
		=> BelongsTo(typeof(TAggregate).Name, aggregateKey);

	public EntityHistoryTypeBuilder<TEntity> BelongsTo(
		string aggregateType,
		Expression<Func<TEntity, object?>> aggregateKey)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(aggregateType);
		_aggregateType = aggregateType;
		_aggregateKeyProperty = GetPropertyName(aggregateKey);
		return this;
	}

	public EntityHistoryTypeBuilder<TEntity> Ignore(Expression<Func<TEntity, object?>> property)
	{
		_ignoredProperties.Add(GetPropertyName(property));
		return this;
	}

	internal EntityHistoryTypeOptions Build()
		=> new(
			typeof(TEntity),
			_entityType,
			_aggregateType ?? _entityType,
			_aggregateKeyProperty,
			_ignoredProperties.ToHashSet());

	private static string GetPropertyName(Expression<Func<TEntity, object?>> expression)
	{
		ArgumentNullException.ThrowIfNull(expression);
		var body = expression.Body is UnaryExpression { NodeType: ExpressionType.Convert } convert
			? convert.Operand
			: expression.Body;

		return body is MemberExpression { Expression: ParameterExpression } member
			? member.Member.Name
			: throw new ArgumentException("Expression must point to a property of the entity.", nameof(expression));
	}
}
