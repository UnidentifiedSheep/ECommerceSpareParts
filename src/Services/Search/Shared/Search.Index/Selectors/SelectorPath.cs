using System.Linq.Expressions;

namespace Search.Index.Selectors;

internal static class SelectorPath
{
	public static string GetName(LambdaExpression selector)
	{
		var parts = new Stack<string>();
		var current = StripConversions(selector.Body);
		while (current is MemberExpression member)
		{
			parts.Push(ToCamelCase(member.Member.Name));
			current = member.Expression is null ? null : StripConversions(member.Expression);
		}

		if (current != selector.Parameters[0] || parts.Count == 0)
			throw new ArgumentException(
				$"Selector '{selector}' is not a member chain, specify the field name explicitly.",
				nameof(selector));

		return string.Join('.', parts);
	}

	private static Expression StripConversions(Expression expression)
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
