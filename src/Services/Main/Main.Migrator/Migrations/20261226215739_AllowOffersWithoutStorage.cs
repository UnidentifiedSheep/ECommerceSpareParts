using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class AllowOffersWithoutStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropUniqueConstraint(
                name: "price_offer_source_source_key_uq",
                schema: "public",
                table: "price_offers");

            migrationBuilder.DropPrimaryKey(
                name: "price_offer_refresh_state_pk",
                schema: "public",
                table: "price_offer_refresh_states");

            migrationBuilder.DropPrimaryKey(
                name: "price_offer_daily_stat_pk",
                schema: "public",
                table: "price_offer_daily_stats");

            migrationBuilder.AlterColumn<string>(
                name: "offer_for_storage",
                schema: "public",
                table: "price_offers",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AddColumn<string>(
                name: "source_warehouse_name",
                schema: "public",
                table: "price_offers",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "storage_name",
                schema: "public",
                table: "price_offer_refresh_states",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AddColumn<long>(
                name: "id",
                schema: "public",
                table: "price_offer_refresh_states",
                type: "bigint",
                nullable: false,
                defaultValue: 0L)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AlterColumn<string>(
                name: "for_storage",
                schema: "public",
                table: "price_offer_daily_stats",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AddColumn<long>(
                name: "id",
                schema: "public",
                table: "price_offer_daily_stats",
                type: "bigint",
                nullable: false,
                defaultValue: 0L)
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.AddPrimaryKey(
                name: "price_offer_refresh_state_pk",
                schema: "public",
                table: "price_offer_refresh_states",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "price_offer_daily_stat_pk",
                schema: "public",
                table: "price_offer_daily_stats",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "price_offer_refresh_state_natural_key_uq",
                schema: "public",
                table: "price_offer_refresh_states",
                columns: new[] { "product_id", "source", "storage_name" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "price_offer_daily_stat_natural_key_uq",
                schema: "public",
                table: "price_offer_daily_stats",
                columns: new[] { "product_id", "source", "for_storage", "day", "currency_id", "price" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.Sql(
                """
                ALTER TABLE public.price_offers
                    ADD CONSTRAINT price_offer_source_source_key_uq
                    UNIQUE NULLS NOT DISTINCT (product_id, source, source_key, offer_for_storage);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM public.price_offers WHERE offer_for_storage IS NULL;");
            migrationBuilder.Sql("DELETE FROM public.price_offer_refresh_states WHERE storage_name IS NULL;");
            migrationBuilder.Sql("DELETE FROM public.price_offer_daily_stats WHERE for_storage IS NULL;");

            migrationBuilder.DropUniqueConstraint(
                name: "price_offer_source_source_key_uq",
                schema: "public",
                table: "price_offers");

            migrationBuilder.DropPrimaryKey(
                name: "price_offer_refresh_state_pk",
                schema: "public",
                table: "price_offer_refresh_states");

            migrationBuilder.DropIndex(
                name: "price_offer_refresh_state_natural_key_uq",
                schema: "public",
                table: "price_offer_refresh_states");

            migrationBuilder.DropPrimaryKey(
                name: "price_offer_daily_stat_pk",
                schema: "public",
                table: "price_offer_daily_stats");

            migrationBuilder.DropIndex(
                name: "price_offer_daily_stat_natural_key_uq",
                schema: "public",
                table: "price_offer_daily_stats");

            migrationBuilder.DropColumn(
                name: "source_warehouse_name",
                schema: "public",
                table: "price_offers");

            migrationBuilder.DropColumn(
                name: "id",
                schema: "public",
                table: "price_offer_refresh_states");

            migrationBuilder.DropColumn(
                name: "id",
                schema: "public",
                table: "price_offer_daily_stats");

            migrationBuilder.AlterColumn<string>(
                name: "offer_for_storage",
                schema: "public",
                table: "price_offers",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "storage_name",
                schema: "public",
                table: "price_offer_refresh_states",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "for_storage",
                schema: "public",
                table: "price_offer_daily_stats",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "price_offer_source_source_key_uq",
                schema: "public",
                table: "price_offers",
                columns: new[] { "product_id", "source", "source_key", "offer_for_storage" });

            migrationBuilder.AddPrimaryKey(
                name: "price_offer_refresh_state_pk",
                schema: "public",
                table: "price_offer_refresh_states",
                columns: new[] { "product_id", "source", "storage_name" });

            migrationBuilder.AddPrimaryKey(
                name: "price_offer_daily_stat_pk",
                schema: "public",
                table: "price_offer_daily_stats",
                columns: new[] { "product_id", "source", "for_storage", "day", "currency_id", "price" });
        }
    }
}
