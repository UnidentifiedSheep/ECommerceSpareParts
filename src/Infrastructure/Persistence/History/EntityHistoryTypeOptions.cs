namespace Persistence.History;

public sealed record EntityHistoryTypeOptions(
	Type ClrType,
	string EntityType,
	string AggregateType,
	IReadOnlyList<string>? AggregateKeyPath,
	IReadOnlySet<string> IgnoredProperties);
