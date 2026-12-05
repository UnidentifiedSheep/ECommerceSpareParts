using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class AddProductMergesAndImageStorageETag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "storage_etag",
                schema: "public",
                table: "product_images",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_merges",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    source_id = table.Column<int>(type: "integer", nullable: false),
                    source_normalized_sku = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    source_producer_id = table.Column<int>(type: "integer", nullable: false),
                    target_id = table.Column<int>(type: "integer", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("product_merges_pk", x => x.id);
                    table.ForeignKey(
                        name: "product_merges_target_id_fk",
                        column: x => x.target_id,
                        principalSchema: "public",
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "product_merges_job_id_index",
                schema: "public",
                table: "product_merges",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "product_merges_source_id_index",
                schema: "public",
                table: "product_merges",
                column: "source_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "product_merges_source_normalized_sku_producer_id_index",
                schema: "public",
                table: "product_merges",
                columns: new[] { "source_normalized_sku", "source_producer_id" });

            migrationBuilder.CreateIndex(
                name: "product_merges_target_id_index",
                schema: "public",
                table: "product_merges",
                column: "target_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_merges",
                schema: "public");

            migrationBuilder.DropColumn(
                name: "storage_etag",
                schema: "public",
                table: "product_images");
        }
    }
}
