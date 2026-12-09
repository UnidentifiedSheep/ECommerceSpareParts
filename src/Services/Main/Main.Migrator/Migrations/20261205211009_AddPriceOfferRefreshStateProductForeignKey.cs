using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceOfferRefreshStateProductForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM public.price_offer_refresh_states AS state
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.products AS product
                    WHERE product.id = state.product_id
                );
                """);

            migrationBuilder.AddForeignKey(
                name: "price_offer_refresh_state_product_id_fk",
                schema: "public",
                table: "price_offer_refresh_states",
                column: "product_id",
                principalSchema: "public",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "price_offer_refresh_state_product_id_fk",
                schema: "public",
                table: "price_offer_refresh_states");
        }
    }
}
