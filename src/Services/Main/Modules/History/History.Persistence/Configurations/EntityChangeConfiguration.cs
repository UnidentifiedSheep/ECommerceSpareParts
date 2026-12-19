using Main.Entities.History;
using Main.Modules.History.Persistence.Static;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.History.Persistence.Configurations;

public sealed class EntityChangeConfiguration : IEntityTypeConfiguration<EntityChange>
{
	public void Configure(EntityTypeBuilder<EntityChange> builder)
	{
		builder.ToTable("entity_changes", "history");
		builder.HasKey(change => change.Id).HasName("entity_changes_pk");
		builder.Property(change => change.Id).HasColumnName("id").ValueGeneratedNever();
		builder.Property(change => change.ChangeSetId).HasColumnName("change_set_id");
		builder.Property<string>(EntityChangeFields.EntityType).HasColumnName("entity_type");
		builder.Property<string>(EntityChangeFields.EntityKey).HasColumnName("entity_key");
		builder.Property<string>(EntityChangeFields.AggregateType).HasColumnName("aggregate_type");
		builder.Property<string>(EntityChangeFields.AggregateKey).HasColumnName("aggregate_key");
		builder.Ignore(change => change.Entity);
		builder.Ignore(change => change.Aggregate);
		builder.Property(change => change.Operation).HasColumnName("operation").HasConversion<string>();
		builder.Property(change => change.Data)
			.HasColumnName("data")
			.HasColumnType("jsonb")
			.HasConversion(data => data.Json, json => EntityChangeData.Restore(json));

		builder.HasIndex(
				[EntityChangeFields.AggregateType, EntityChangeFields.AggregateKey, nameof(EntityChange.ChangeSetId)],
				"entity_changes_aggregate_type_aggregate_key_change_set_id_idx")
			.IsDescending(false, false, true);
		builder.HasIndex(
				[EntityChangeFields.EntityType, EntityChangeFields.EntityKey, nameof(EntityChange.ChangeSetId)],
				"entity_changes_entity_type_entity_key_change_set_id_idx")
			.IsDescending(false, false, true);
		builder.HasIndex(change => change.ChangeSetId, "entity_changes_change_set_id_idx");
	}
}
