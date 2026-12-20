using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Entities.Order.History;

public sealed class OrderFulfillmentHistory : IHistoryModel
{
	[SchemaDependsOnEntity(SchemaEntity.SaleContent)]
	public int SaleContentId { get; set; }

	public Diff<int?>? Quantity { get; set; }
}
