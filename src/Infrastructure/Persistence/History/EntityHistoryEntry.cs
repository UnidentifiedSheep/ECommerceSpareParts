using Domain.CommonEntities.History;
using Domain.CommonEnums;

namespace Persistence.History;

public sealed record EntityHistoryEntry(
	string EntityType,
	string EntityKey,
	string AggregateType,
	string AggregateKey,
	EntityHistoryOperation Operation,
	IReadOnlyDictionary<string, EntityPropertyChange> Changes,
	IReadOnlyCollection<EntityHistoryReason>? Reasons = null);
