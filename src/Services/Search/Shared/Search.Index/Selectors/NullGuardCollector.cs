using System.Linq.Expressions;

namespace Search.Index.Selectors;

internal sealed class NullGuardCollector(ParameterExpression root) : ExpressionVisitor
{
	private readonly List<Expression> _targets = [];

	public static Expression? Collect(Expression body, ParameterExpression root)
	{
		var collector = new NullGuardCollector(root);
		collector.Visit(body);
		Expression? guard = null;
		foreach (var target in collector._targets)
		{
			var check = Expression.NotEqual(target, Expression.Constant(null, target.Type));
			guard = guard is null ? check : Expression.AndAlso(guard, check);
		}

		return guard;
	}

	protected override Expression VisitMember(MemberExpression node)
	{
		var visited = base.VisitMember(node);
		if (node.Expression is { } target && target != root && SelectorCompiler.CanBeNull(target.Type))
			_targets.Add(target);
		return visited;
	}
}
