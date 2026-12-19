using System.Linq.Expressions;

namespace Persistence.History;

public sealed class EntityHistoryTypeBuilder<TEntity> where TEntity : class
{
	private readonly HashSet<string> _ignoredProperties = [];
	private IReadOnlyList<string>? _aggregateKeyPath;
	private string? _aggregateType;

	public EntityHistoryTypeBuilder<TEntity> BelongsTo<TAggregate>(Expression<Func<TEntity, object?>> aggregateKey)
	{
		_aggregateType = typeof(TAggregate).Name;
		_aggregateKeyPath = GetMemberPath(aggregateKey);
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
			typeof(TEntity).Name,
			_aggregateType ?? typeof(TEntity).Name,
			_aggregateKeyPath,
			_ignoredProperties.ToHashSet());

	private static string GetPropertyName(Expression<Func<TEntity, object?>> expression)
	{
		var path = GetMemberPath(expression);
		return path.Count == 1
			? path[0]
			: throw new ArgumentException("Expression must point to a property of the entity.", nameof(expression));
	}

	private static IReadOnlyList<string> GetMemberPath(Expression<Func<TEntity, object?>> expression)
	{
		ArgumentNullException.ThrowIfNull(expression);
		var body = expression.Body is UnaryExpression { NodeType: ExpressionType.Convert } convert
			? convert.Operand
			: expression.Body;

		var path = new List<string>();
		while (body is MemberExpression member)
		{
			path.Insert(0, member.Member.Name);
			body = member.Expression;
		}

		return body is ParameterExpression && path.Count > 0
			? path
			: throw new ArgumentException(
				"Expression must point to a property of the entity or of its references.",
				nameof(expression));
	}
}
