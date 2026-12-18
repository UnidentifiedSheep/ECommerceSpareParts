using Locan.Core.Interfaces;

namespace Persistence.History;

public sealed record EntityHistoryTypeOptions(
	Type ClrType,
	string EntityType,
	ILocalizableMessage? DisplayName,
	string AggregateType,
	IReadOnlyList<string>? AggregateKeyPath,
	IReadOnlySet<string> IgnoredProperties,
	IReadOnlyDictionary<string, ILocalizableMessage> PropertyNames);
