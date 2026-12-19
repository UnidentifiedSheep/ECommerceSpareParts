using Main.Entities.Order.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Persistence.History;
using Persistence.Interfaces;

namespace Main.Modules.Order.Persistence.Configurations.Order;

public class OrderConfiguration : IEntityTypeConfiguration<Entities.Order.Order.Order>
{
	public void Configure(EntityTypeBuilder<Entities.Order.Order.Order> builder)
	{
		builder.ToTable("orders", "public");

		builder.HasKey(e => e.Id).HasName("orders_pk");

		builder.HasIndex(e => e.CurrencyId, "orders_currency_id_index");

		builder.HasIndex(e => e.OrganizationId, "orders_organization_id_index");

		builder.HasIndex(e => e.Status, "orders_status_index");

		builder.HasIndex(e => e.FulfillmentStatus, "orders_fulfillment_status_index");

		builder.HasIndex(e => e.UserId, "orders_user_id_index");

		builder.HasIndex(e => e.StorageCode, "orders_storage_code_index");

		builder.HasIndex(e => e.ConfirmedByUserId, "orders_confirmed_by_user_id_index");

		builder
			.Property(e => e.Id)
			.HasColumnName("id")
			.ValueGeneratedNever();

		builder.Property(e => e.CurrencyId).HasColumnName("currency_id");

		builder.Property(e => e.StorageCode).HasMaxLength(128).HasColumnName("storage_code");

		builder.Property(e => e.ConfirmedAt).HasColumnName("confirmed_at");

		builder.Property(e => e.ConfirmedByUserId).HasColumnName("confirmed_by_user_id");

		builder.Property(e => e.FulfillmentStatus).HasColumnName("fulfillment_status");

		builder.Property(e => e.OrganizationId).HasColumnName("organization_id");

		builder.Property(e => e.Source).HasColumnName("source");

		builder.Property(e => e.Status).HasColumnName("status");

		builder.Property(e => e.UserId).HasColumnName("user_id");

		builder.Property(e => e.RowVersion).HasColumnName("xmin").IsRowVersion();

		builder
			.Navigation(e => e.Items)
			.HasField("_items")
			.UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}

public sealed class OrderHistoryConfiguration
	: IEntityHistoryConfiguration<Entities.Order.Order.Order, OrderHistory>
{
	public void Configure(EntityHistoryBuilder<Entities.Order.Order.Order, OrderHistory> builder)
		=> builder
			.Track(h => h.Status, e => e.Status)
			.Track(h => h.FulfillmentStatus, e => e.FulfillmentStatus)
			.Track(h => h.UserId, e => e.UserId)
			.Track(h => h.CurrencyId, e => e.CurrencyId)
			.Track(h => h.StorageCode, e => e.StorageCode)
			.Track(h => h.ConfirmedByUserId, e => e.ConfirmedByUserId);
}
