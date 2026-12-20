using System.Linq.Expressions;

namespace Main.Modules.History.Persistence.Builders;

internal sealed record HistoryFieldDefinition
{
	public required LambdaExpression Target { get; init; }
	public required string SourceProperty { get; init; }
	public required Type ValueType { get; init; }
	public required bool IsTracked { get; init; }
}
