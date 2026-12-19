using Domain.Keys;
using Locan.Core.Interfaces;
using Main.Entities.History;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Persistence.Builders;
using Main.Modules.History.Persistence.Scope;
using Persistence.Context;
using Security.Core.Interfaces;

namespace Main.Modules.History.Persistence.Writers;

internal sealed class EntityHistoryWriter(
	UnifiedDbContext context,
	EntityHistoryRegistry registry,
	HistoryScope scope,
	TimeProvider timeProvider,
	IUserContext userContext) : IEntityHistoryWriter
{
	public void Created<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class, IHistoryModel
		=> Record(entity, aggregate, EntityChangeOperation.Create, fields, reasons);

	public void Updated<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class, IHistoryModel
		=> Record(entity, aggregate, EntityChangeOperation.Update, fields, reasons);

	public void Deleted<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		THistory fields,
		params IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class, IHistoryModel
		=> Record(entity, aggregate, EntityChangeOperation.Delete, fields, reasons);

	private void Record<THistory>(
		EntityReference entity,
		EntityReference aggregate,
		EntityChangeOperation operation,
		THistory fields,
		IReadOnlyList<ILocalizableMessage> reasons)
		where THistory : class, IHistoryModel
	{
		if (context.Database.CurrentTransaction is null)
			throw new InvalidOperationException("Entity history requires an active transaction.");
		if (!registry.TryGet(entity.Type, out var options) || options.HistoryType != typeof(THistory))
			throw new InvalidOperationException(
				$"History model '{typeof(THistory).Name}' is not configured for entity '{entity.Type}'.");

		scope.GetOrStart(timeProvider.GetUtcNow().UtcDateTime, userContext.UserIdOrNull)
			.Record(entity, aggregate, operation, EntityChangeData.Create(fields, reasons));
	}
}
