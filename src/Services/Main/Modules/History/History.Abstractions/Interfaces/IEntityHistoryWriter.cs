using Domain.Keys;
using Locan.Core.Interfaces;

namespace Main.Modules.History.Abstractions.Interfaces;

public interface IEntityHistoryWriter
{
	void Created<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class;

	void Updated<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class;

	void Deleted<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class;
}
