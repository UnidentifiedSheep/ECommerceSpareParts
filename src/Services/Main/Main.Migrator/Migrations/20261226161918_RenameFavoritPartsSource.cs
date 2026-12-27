using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class RenameFavoritPartsSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE public.price_offers SET source = 'FavoritParts' WHERE source = 'FavoriteParts';");
            migrationBuilder.Sql("UPDATE public.price_offer_daily_stats SET source = 'FavoritParts' WHERE source = 'FavoriteParts';");
            migrationBuilder.Sql("UPDATE public.price_offer_refresh_states SET source = 'FavoritParts' WHERE source = 'FavoriteParts';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE public.price_offers SET source = 'FavoriteParts' WHERE source = 'FavoritParts';");
            migrationBuilder.Sql("UPDATE public.price_offer_daily_stats SET source = 'FavoriteParts' WHERE source = 'FavoritParts';");
            migrationBuilder.Sql("UPDATE public.price_offer_refresh_states SET source = 'FavoriteParts' WHERE source = 'FavoritParts';");
        }
    }
}
