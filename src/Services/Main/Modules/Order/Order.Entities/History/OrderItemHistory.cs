using Main.Entities.Order.Enums.Orders;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Entities.Order.History;

public sealed class OrderItemHistory : IHistoryModel
{
	[SchemaDependsOnEntity(SchemaEntity.Product)]
	public int ProductId { get; set; }

	[SchemaDependsOnEntity(SchemaEntity.Product)]
	public Diff<int?>? Product { get; set; }

	public Diff<int?>? Count { get; set; }
	public Diff<decimal?>? UnitPrice { get; set; }
	public Diff<decimal?>? DiscountedPrice { get; set; }
	public Diff<PriceOrigin?>? PriceOrigin { get; set; }
}
