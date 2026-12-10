using System.Linq.Expressions;

namespace Search.Index.Selectors;

internal static class SelectorPath
{
	public static string GetName(LambdaExpression selector)
		=> TryGetName(selector) ?? throw new ArgumentException(
			$"Selector '{selector}' is not a member chain, specify the field name explicitly.",
			nameof(selector));

	public static string? TryGetName(LambdaExpression selector)
		=> TryGetPath(selector.Body, selector.Parameters[0]);

	public static string? TryGetPath(Expression expression, ParameterExpression parameter)
	{
		var parts = new Stack<string>();
		Expression? current = StripConversions(expression);
		while (current is MemberExpression member)
		{
			parts.Push(ToCamelCase(member.Member.Name));
			current = member.Expression is null ? null : StripConversions(member.Expression);
		}

		return current == parameter && parts.Count > 0 ? string.Join('.', parts) : null;
	}

	public static Expression StripConversions(Expression expression)
	{
		while (expression is UnaryExpression
			{
				NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked
			} unary)
			expression = unary.Operand;
		return expression;
	}

	private static string ToCamelCase(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
