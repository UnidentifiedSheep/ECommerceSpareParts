using Main.Entities.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Main.Modules.History.Persistence.Configurations;

public sealed class ChangeSetConfiguration : IEntityTypeConfiguration<ChangeSet>
{
	public void Configure(EntityTypeBuilder<ChangeSet> builder)
	{
		builder.ToTable("change_sets", "history");
		builder.HasKey(changeSet => changeSet.Id).HasName("change_sets_pk");
		builder.Property(changeSet => changeSet.Id).HasColumnName("id").ValueGeneratedNever();
		builder.Property(changeSet => changeSet.OccurredAt).HasColumnName("occurred_at");
		builder.Property(changeSet => changeSet.ActorId).HasColumnName("actor_id");

		builder.HasMany(changeSet => changeSet.Changes)
			.WithOne()
			.HasForeignKey(change => change.ChangeSetId)
			.OnDelete(DeleteBehavior.Cascade)
			.HasConstraintName("entity_changes_change_set_id_fk");
		builder.Navigation(changeSet => changeSet.Changes)
			.HasField("_changes")
			.UsePropertyAccessMode(PropertyAccessMode.Field);
	}
}
