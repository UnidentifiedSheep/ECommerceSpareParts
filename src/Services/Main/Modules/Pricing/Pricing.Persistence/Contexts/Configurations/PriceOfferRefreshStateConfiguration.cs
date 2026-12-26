using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Entities.Offers;

namespace Pricing.Persistence.Contexts.Configurations;

public class PriceOfferRefreshStateConfiguration : IEntityTypeConfiguration<PriceOfferRefreshState>
{
	public void Configure(EntityTypeBuilder<PriceOfferRefreshState> builder)
	{
		builder.ToTable("price_offer_refresh_states", "public");

		builder.HasKey(e => e.Id).HasName("price_offer_refresh_state_pk");

		builder
			.HasIndex(
				e => new
				{
					e.ProductId,
					e.Source,
					e.StorageCode
				},
				"price_offer_refresh_state_natural_key_uq")
			.IsUnique()
			.AreNullsDistinct(false);

		builder.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();

		builder.Property(e => e.ProductId).HasColumnName("product_id");

		builder.Property(e => e.Source).HasMaxLength(64).HasColumnName("source");

		builder.Property(e => e.StorageCode).HasMaxLength(128).HasColumnName("storage_name");

		builder.Property(e => e.LastOffersUpdatedAt).HasColumnName("last_offers_updated_at");

		builder.Property(e => e.LastOffersCount).HasColumnName("last_offers_count");
	}
}
