using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class AddHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "history");

            migrationBuilder.CreateTable(
                name: "change_sets",
                schema: "history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("change_sets_pk", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "entity_changes",
                schema: "history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type = table.Column<string>(type: "text", nullable: false),
                    entity_key = table.Column<string>(type: "text", nullable: false),
                    aggregate_type = table.Column<string>(type: "text", nullable: false),
                    aggregate_key = table.Column<string>(type: "text", nullable: false),
                    change_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation = table.Column<string>(type: "text", nullable: false),
                    data = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("entity_changes_pk", x => x.id);
                    table.ForeignKey(
                        name: "entity_changes_change_set_id_fk",
                        column: x => x.change_set_id,
                        principalSchema: "history",
                        principalTable: "change_sets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "entity_changes_aggregate_type_aggregate_key_change_set_id_idx",
                schema: "history",
                table: "entity_changes",
                columns: new[] { "aggregate_type", "aggregate_key", "change_set_id" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "entity_changes_change_set_id_idx",
                schema: "history",
                table: "entity_changes",
                column: "change_set_id");

            migrationBuilder.CreateIndex(
                name: "entity_changes_entity_type_entity_key_change_set_id_idx",
                schema: "history",
                table: "entity_changes",
                columns: new[] { "entity_type", "entity_key", "change_set_id" },
                descending: new[] { false, false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entity_changes",
                schema: "history");

            migrationBuilder.DropTable(
                name: "change_sets",
                schema: "history");
        }
    }
}
