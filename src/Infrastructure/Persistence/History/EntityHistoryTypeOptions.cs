namespace Persistence.History;

public sealed record EntityHistoryTypeOptions(
	Type ClrType,
	string EntityType,
	string AggregateType,
	string? AggregateKeyProperty,
	IReadOnlySet<string> IgnoredProperties);
