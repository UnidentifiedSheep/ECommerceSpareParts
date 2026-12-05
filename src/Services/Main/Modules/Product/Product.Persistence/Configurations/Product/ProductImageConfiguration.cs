using Main.Entities.Product.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.Product.Persistence.Configurations.Product;

public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
	public void Configure(EntityTypeBuilder<ProductImage> builder)
	{
		builder.ToTable("product_images", "public");

		builder
			.HasKey(e => new
			{
				e.ProductId, e.StorageKey
			})
			.HasName("product_images_pk");

		builder.HasIndex(e => e.StorageKey, "product_images_storage_key_uindex").IsUnique();

		builder.Property(e => e.ProductId).HasColumnName("product_id");

		builder.Property(e => e.StorageKey).HasColumnName("storage_key").HasMaxLength(255);

		builder
			.Property(e => e.StorageETag)
			.HasColumnName("storage_etag")
			.HasMaxLength(ProductImage.StorageETagMaxLength);

		builder
			.HasOne<Entities.Product.Product.Product>()
			.WithMany(p => p.Images)
			.HasForeignKey(x => x.ProductId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("product_images_product_id_fk");
	}
}
