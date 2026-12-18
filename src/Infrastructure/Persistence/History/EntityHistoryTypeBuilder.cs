using System.Linq.Expressions;
using Locan.Core.Interfaces;

namespace Persistence.History;

public sealed class EntityHistoryTypeBuilder<TEntity> where TEntity : class
{
	private readonly HashSet<string> _ignoredProperties = [];
	private readonly Dictionary<string, ILocalizableMessage> _propertyNames = [];
	private ILocalizableMessage? _displayName;
	private IReadOnlyList<string>? _aggregateKeyPath;
	private string? _aggregateType;
	private string _entityType = typeof(TEntity).Name;

	public EntityHistoryTypeBuilder<TEntity> HasName(string entityType)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
		_entityType = entityType;
		return this;
	}

	public EntityHistoryTypeBuilder<TEntity> HasDisplayName(ILocalizableMessage displayName)
	{
		ArgumentNullException.ThrowIfNull(displayName);
		_displayName = displayName;
		return this;
	}

	public EntityHistoryTypeBuilder<TEntity> Property(
		Expression<Func<TEntity, object?>> property,
		ILocalizableMessage displayName)
	{
		ArgumentNullException.ThrowIfNull(displayName);
		_propertyNames[GetPropertyName(property)] = displayName;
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
			_entityType,
			_displayName,
			_aggregateType ?? _entityType,
			_aggregateKeyPath,
			_ignoredProperties.ToHashSet(),
			new Dictionary<string, ILocalizableMessage>(_propertyNames));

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
