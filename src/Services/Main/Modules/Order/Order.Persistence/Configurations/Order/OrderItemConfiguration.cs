using Main.Entities.Order.History;
using Main.Entities.Order.Order;
using Main.Modules.History.Abstractions.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.Order.Persistence.Configurations.Order;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
	public void Configure(EntityTypeBuilder<OrderItem> builder)
	{
		builder.ToTable("order_items", "public");

		builder.HasKey(e => e.Id).HasName("order_items_pk");

		builder.HasIndex(e => e.ProductId, "order_items_product_id_index");

		builder.HasIndex(e => e.OrderId, "order_items_order_id_index");

		builder
			.Property(e => e.Id)
			.HasColumnName("id");

		builder.Property(e => e.ProductId).HasColumnName("product_id");

		builder.Property(e => e.Count).HasColumnName("count");

		builder.Property(e => e.UnitPrice).HasColumnName("unit_price");

		builder.Property(e => e.DiscountedPrice).HasColumnName("discounted_price");

		builder.Property(e => e.PriceOrigin).HasColumnName("price_origin");

		builder.Property(e => e.OrderId).HasColumnName("order_id");

		builder.Property(e => e.SignedPrice).HasColumnName("signed_price");

		builder
			.HasOne(e => e.Order)
			.WithMany(e => e.Items)
			.HasForeignKey(d => d.OrderId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("order_items_orders_id_fk");

		builder
			.Navigation(e => e.Fulfillments)
			.HasField("_fulfillments")
			.UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}

public sealed class OrderItemHistoryConfiguration : IEntityHistoryConfiguration<OrderItem, OrderItemHistory>
{
	public void Configure(IEntityHistoryBuilder<OrderItem, OrderItemHistory> builder)
		=> builder
			.BelongsTo<Entities.Order.Order.Order>(x => x.OrderId)
			.Describe(h => h.ProductId, e => e.ProductId)
			.Track(h => h.Product, e => e.ProductId)
			.Track(h => h.Count, e => e.Count)
			.Track(h => h.UnitPrice, e => e.UnitPrice)
			.Track(h => h.DiscountedPrice, e => e.DiscountedPrice)
			.Track(h => h.PriceOrigin, e => e.PriceOrigin);
}
