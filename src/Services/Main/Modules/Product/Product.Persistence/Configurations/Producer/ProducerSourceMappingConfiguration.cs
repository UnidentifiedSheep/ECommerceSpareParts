using Main.Entities.Product.Producer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.Product.Persistence.Configurations.Producer;

public class ProducerSourceMappingConfiguration : IEntityTypeConfiguration<ProducerSourceMapping>
{
	public void Configure(EntityTypeBuilder<ProducerSourceMapping> builder)
	{
		builder.ToTable("producer_source_mappings", "public");

		builder.HasKey(e => e.Id).HasName("producer_source_mappings_pk");

		builder.Property(e => e.Id).HasColumnName("id");

		builder.Property(e => e.Source).HasColumnName("source").HasMaxLength(32);

		builder.Property(e => e.ProducerId).HasColumnName("producer_id");

		builder
			.Property(e => e.Name)
			.HasColumnName("source_producer_name")
			.HasMaxLength(128);

		builder
			.Property(e => e.NormalizedName)
			.HasColumnName("normalized_source_producer_name")
			.HasMaxLength(128);

		builder
			.HasAlternateKey(e => new
			{
				e.NormalizedName, e.Source
			})
			.HasName("producer_source_mappings_source_name_key");

		builder
			.HasOne<Entities.Product.Producer.Producer>()
			.WithMany(e => e.SourceMappings)
			.HasForeignKey(d => d.ProducerId)
			.OnDelete(DeleteBehavior.Restrict)
			.HasConstraintName("producer_source_mappings_producer_id_fk");
	}
}
