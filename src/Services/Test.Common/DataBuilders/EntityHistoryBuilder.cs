using Domain.CommonEntities.History;
using Domain.CommonEnums;
using Persistence.History;

namespace Tests.DataBuilders;

internal sealed class EntityHistoryBuilder
{
	private IReadOnlyDictionary<string, EntityPropertyChange> _changes =
		new Dictionary<string, EntityPropertyChange> { ["state"] = new("Draft", "Confirmed") };

	private EntityHistoryReason[] _reasons = [];

	public EntityHistoryBuilder WithChanges(IReadOnlyDictionary<string, EntityPropertyChange> changes)
	{
		_changes = changes;
		return this;
	}

	public EntityHistoryBuilder WithReasons(params EntityHistoryReason[] reasons)
	{
		_reasons = reasons;
		return this;
	}

	public EntityHistoryEntry BuildEntry()
		=> new(
			"Order",
			"[42]",
			"Order",
			"[42]",
			EntityHistoryOperation.Update,
			_changes,
			_reasons);

	public EntityHistory Build()
		=> EntityHistory.Create(
			BuildEntry(),
			Guid.NewGuid(),
			DateTime.UtcNow,
			Guid.NewGuid());
}
