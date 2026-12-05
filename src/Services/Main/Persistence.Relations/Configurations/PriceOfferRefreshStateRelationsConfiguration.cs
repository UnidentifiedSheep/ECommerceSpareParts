using Main.Entities.Product.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Entities.Offers;

namespace Persistence.Relations.Configurations;

public sealed class PriceOfferRefreshStateRelationsConfiguration : IEntityTypeConfiguration<PriceOfferRefreshState>
{
	public void Configure(EntityTypeBuilder<PriceOfferRefreshState> builder)
		=> builder
			.HasOne<Product>()
			.WithMany()
			.HasForeignKey(x => x.ProductId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("price_offer_refresh_state_product_id_fk");
}
