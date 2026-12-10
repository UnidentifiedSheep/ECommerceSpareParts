using System.Linq.Expressions;

namespace Search.Index.Selectors;

internal static class SelectorCompiler
{
	public static ValueGetter<TEntity, TValue> Compile<TEntity, TValue>(LambdaExpression selector)
	{
		var entity = selector.Parameters[0];
		var value = Expression.Parameter(typeof(TValue).MakeByRefType(), "value");
		var result = Expression.Variable(selector.Body.Type, "result");
		var exit = Expression.Label(typeof(bool), "exit");
		var missing = Expression.Return(exit, Expression.Constant(false));
		var body = new List<Expression>();

		if (NullGuardCollector.Collect(selector.Body, entity) is { } guard)
			body.Add(Expression.IfThen(Expression.Not(guard), missing));

		body.Add(Expression.Assign(result, selector.Body));
		if (CanBeNull(result.Type))
			body.Add(Expression.IfThen(
				Expression.Equal(result, Expression.Constant(null, result.Type)),
				missing));

		Expression unwrapped = Nullable.GetUnderlyingType(result.Type) is null
			? result
			: Expression.Property(result, "Value");
		if (unwrapped.Type != typeof(TValue))
			unwrapped = Expression.Convert(unwrapped, typeof(TValue));

		body.Add(Expression.Assign(value, unwrapped));
		body.Add(Expression.Label(exit, Expression.Constant(true)));

		return Expression
			.Lambda<ValueGetter<TEntity, TValue>>(
				Expression.Block(new[] { result }, body),
				entity,
				value)
			.Compile();
	}

	public static bool CanBeNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) is not null;
}
