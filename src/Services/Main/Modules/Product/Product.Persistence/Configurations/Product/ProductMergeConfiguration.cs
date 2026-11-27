using Main.Entities.Product.Product;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.Product.Persistence.Configurations.Product;

public class ProductMergeConfiguration : IEntityTypeConfiguration<ProductMerge>
{
	public void Configure(EntityTypeBuilder<ProductMerge> builder)
	{
		builder.ToTable("product_merges", "public");
		builder.HasKey(e => e.Id).HasName("product_merges_pk");

		builder.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
		builder.Property(e => e.SourceId).HasColumnName("source_id");
		builder.Property(e => e.SourceNormalizedSku).HasColumnName("source_normalized_sku").HasMaxLength(128);
		builder.Property(e => e.SourceProducerId).HasColumnName("source_producer_id");
		builder.Property(e => e.TargetId).HasColumnName("target_id");
		builder.Property(e => e.JobId).HasColumnName("job_id");
		builder.Property(e => e.CreatedBy).HasColumnName("created_by");
		builder.Property(e => e.CreatedAt).HasColumnName("created_at");

		builder.HasIndex(e => e.SourceId, "product_merges_source_id_index").IsUnique();
		builder.HasIndex(e => e.TargetId, "product_merges_target_id_index");
		builder.HasIndex(e => e.JobId, "product_merges_job_id_index");
		builder.HasIndex(
			e => new
			{
				e.SourceNormalizedSku, e.SourceProducerId
			},
			"product_merges_source_normalized_sku_producer_id_index");

		builder
			.HasOne(e => e.Target)
			.WithMany()
			.HasForeignKey(e => e.TargetId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("product_merges_target_id_fk");
	}
}
