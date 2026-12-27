using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class RenameProducerSourceMappings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "producer_supplier_mappings",
                schema: "public",
                newName: "producer_source_mappings",
                newSchema: "public");

            migrationBuilder.RenameColumn(
                name: "supplier",
                schema: "public",
                table: "producer_source_mappings",
                newName: "source");

            migrationBuilder.RenameColumn(
                name: "producer_supplier_name",
                schema: "public",
                table: "producer_source_mappings",
                newName: "source_producer_name");

            migrationBuilder.RenameColumn(
                name: "normalized_producer_supplier_name",
                schema: "public",
                table: "producer_source_mappings",
                newName: "normalized_source_producer_name");

            migrationBuilder.RenameIndex(
                name: "IX_producer_supplier_mappings_producer_id",
                schema: "public",
                table: "producer_source_mappings",
                newName: "IX_producer_source_mappings_producer_id");

            migrationBuilder.Sql(
                """
                ALTER TABLE public.producer_source_mappings RENAME CONSTRAINT producer_supplier_mappings_pk TO producer_source_mappings_pk;
                ALTER TABLE public.producer_source_mappings RENAME CONSTRAINT producer_supplier_mappings_supplier_name_key TO producer_source_mappings_source_name_key;
                ALTER TABLE public.producer_source_mappings RENAME CONSTRAINT producer_supplier_mappings_producer_id_fk TO producer_source_mappings_producer_id_fk;
                ALTER SEQUENCE public.producer_supplier_mappings_id_seq RENAME TO producer_source_mappings_id_seq;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "producer_source_mappings",
                schema: "public",
                newName: "producer_supplier_mappings",
                newSchema: "public");

            migrationBuilder.RenameColumn(
                name: "source",
                schema: "public",
                table: "producer_supplier_mappings",
                newName: "supplier");

            migrationBuilder.RenameColumn(
                name: "source_producer_name",
                schema: "public",
                table: "producer_supplier_mappings",
                newName: "producer_supplier_name");

            migrationBuilder.RenameColumn(
                name: "normalized_source_producer_name",
                schema: "public",
                table: "producer_supplier_mappings",
                newName: "normalized_producer_supplier_name");

            migrationBuilder.RenameIndex(
                name: "IX_producer_source_mappings_producer_id",
                schema: "public",
                table: "producer_supplier_mappings",
                newName: "IX_producer_supplier_mappings_producer_id");

            migrationBuilder.Sql(
                """
                ALTER TABLE public.producer_supplier_mappings RENAME CONSTRAINT producer_source_mappings_pk TO producer_supplier_mappings_pk;
                ALTER TABLE public.producer_supplier_mappings RENAME CONSTRAINT producer_source_mappings_source_name_key TO producer_supplier_mappings_supplier_name_key;
                ALTER TABLE public.producer_supplier_mappings RENAME CONSTRAINT producer_source_mappings_producer_id_fk TO producer_supplier_mappings_producer_id_fk;
                ALTER SEQUENCE public.producer_source_mappings_id_seq RENAME TO producer_supplier_mappings_id_seq;
                """);
        }
    }
}
