using Main.Entities.History;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using Main.Modules.History.Persistence.Builders;

namespace Main.Modules.History.Persistence.Readers;

internal sealed class HistoryFieldsReader(EntityHistoryRegistry registry)
{
	public IHistoryModel Read(string entityType, EntityChangeData data)
		=> registry.TryGet(entityType, out var options)
			? options.ReadFields(data.Json)
			: new UnknownHistoryModel(data.Fields);
}
