using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.History;
using Persistence.Interfaces;

namespace Main.Modules.Order.Persistence.Configurations.Order;

public sealed class OrderFulfillmentConfiguration : IEntityTypeConfiguration<OrderFulfillment>
{
	public void Configure(EntityTypeBuilder<OrderFulfillment> builder)
	{
		builder.ToTable("order_fulfillments", "public");
		builder.HasKey(item => new { item.OrderItemId, item.SaleContentId }).HasName("order_fulfillments_pk");
		builder.Property(item => item.OrderItemId).HasColumnName("order_item_id");
		builder.Property(item => item.SaleContentId).HasColumnName("sale_content_id");
		builder.Property(item => item.Quantity).HasColumnName("quantity");
		builder.HasIndex(item => item.SaleContentId, "order_fulfillments_sale_content_id_index");

		builder.HasOne(item => item.OrderItem)
			.WithMany(item => item.Fulfillments)
			.HasForeignKey(item => item.OrderItemId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("order_fulfillments_order_item_id_fk");
	}
}

public sealed class OrderFulfillmentHistoryConfiguration
	: IEntityHistoryConfiguration<OrderFulfillment, OrderFulfillmentHistory>
{
	public void Configure(EntityHistoryBuilder<OrderFulfillment, OrderFulfillmentHistory> builder)
		=> builder
			.BelongsTo<Entities.Order.Order.Order>(x => x.OrderItem.OrderId)
			.Context(h => h.SaleContentId, e => e.SaleContentId)
			.Track(h => h.Quantity, e => e.Quantity);
}
