using Domain.CommonEntities.History;
using Domain.CommonEnums;
using Persistence.History;

namespace Tests.DataBuilders;

internal sealed class EntityHistoryBuilder
{
	private object _changes = new Dictionary<string, object> { ["state"] = new Diff<string>("Draft", "Confirmed") };

	private EntityHistoryReason[] _reasons = [];

	public EntityHistoryBuilder WithChanges(object changes)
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
