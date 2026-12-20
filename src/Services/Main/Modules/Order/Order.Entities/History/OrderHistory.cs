using Main.Entities.Order.Enums.Orders;
using Main.Modules.History.Abstractions.Interfaces;
using Main.Modules.History.Abstractions.Models;
using SchemaGeneration.Abstractions.Attributes;
using SchemaGeneration.Abstractions.Enums;

namespace Main.Entities.Order.History;

public sealed class OrderHistory : IHistoryModel
{
	public Diff<OrderStatus?>? Status { get; set; }
	public Diff<OrderFulfillmentStatus?>? FulfillmentStatus { get; set; }

	[SchemaDependsOnEntity(SchemaEntity.User)]
	public Diff<Guid?>? UserId { get; set; }

	[SchemaDependsOnEntity(SchemaEntity.Currency)]
	public Diff<int?>? CurrencyId { get; set; }

	[SchemaDependsOnEntity(SchemaEntity.Storage)]
	public Diff<string?>? StorageCode { get; set; }

	[SchemaDependsOnEntity(SchemaEntity.User)]
	public Diff<Guid?>? ConfirmedByUserId { get; set; }
}
