using Main.Entities.History;
using Main.Modules.History.Abstractions.Models;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Main.Modules.History.Persistence.Builders;

internal interface IHistoryField<in THistory>
{
	bool Apply(THistory history, EntityEntry entry, EntityChangeOperation operation);
}

internal sealed class TrackedHistoryField<THistory, TValue>(string property, Action<THistory, Diff<TValue>?> set)
	: IHistoryField<THistory>
{
	public bool Apply(THistory history, EntityEntry entry, EntityChangeOperation operation)
	{
		var prev = operation == EntityChangeOperation.Create ? default : HistoryValues.Read<TValue>(entry.OriginalValues, property);
		var next = operation == EntityChangeOperation.Delete ? default : HistoryValues.Read<TValue>(entry.CurrentValues, property);
		if (EqualityComparer<TValue>.Default.Equals(prev, next))
			return false;

		set(history, new Diff<TValue>(prev!, next!));
		return true;
	}
}

internal sealed class DescribedHistoryField<THistory, TValue>(string property, Action<THistory, TValue> set)
	: IHistoryField<THistory>
{
	public bool Apply(THistory history, EntityEntry entry, EntityChangeOperation operation)
	{
		var values = operation == EntityChangeOperation.Delete ? entry.OriginalValues : entry.CurrentValues;
		set(history, HistoryValues.Read<TValue>(values, property)!);
		return false;
	}
}

internal static class HistoryValues
{
	public static TValue? Read<TValue>(PropertyValues values, string property)
		=> values[property] is { } value ? (TValue)value : default;
}
