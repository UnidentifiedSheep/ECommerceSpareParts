using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Main.Migrator.Migrations
{
    /// <inheritdoc />
    public partial class OrderIssueRedesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "order_fulfillments_order_item_id_fk",
                schema: "public",
                table: "order_fulfillments");

            migrationBuilder.DropForeignKey(
                name: "order_fulfillments_sale_content_id_fk",
                schema: "public",
                table: "order_fulfillments");

            migrationBuilder.Sql(
                """
                DELETE FROM public.order_fulfillments
                WHERE order_item_id IN (SELECT id FROM public.order_items WHERE is_deleted);

                DELETE FROM public.order_items WHERE is_deleted;

                UPDATE public.orders SET status = 'Cancelled' WHERE status = 'Deleted';

                UPDATE public.orders
                SET fulfillment_status = CASE fulfillment_status
                    WHEN 'NotAvailable' THEN 'None'
                    WHEN 'PartiallyAvailable' THEN 'Partial'
                    WHEN 'FullyAvailable' THEN 'Full'
                    ELSE fulfillment_status
                END;
                """);

            migrationBuilder.DropColumn(
                name: "is_deleted",
                schema: "public",
                table: "order_items");

            migrationBuilder.RenameColumn(
                name: "covered_quantity",
                schema: "public",
                table: "order_fulfillments",
                newName: "quantity");

            migrationBuilder.AddColumn<string>(
                name: "storage_code",
                schema: "public",
                table: "orders",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "discounted_price",
                schema: "public",
                table: "order_items",
                type: "numeric",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "orders_storage_code_index",
                schema: "public",
                table: "orders",
                column: "storage_code");

            migrationBuilder.AddForeignKey(
                name: "order_fulfillments_order_item_id_fk",
                schema: "public",
                table: "order_fulfillments",
                column: "order_item_id",
                principalSchema: "public",
                principalTable: "order_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "order_fulfillments_sale_content_id_fk",
                schema: "public",
                table: "order_fulfillments",
                column: "sale_content_id",
                principalSchema: "public",
                principalTable: "sale_content",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "orders_storage_code_fk",
                schema: "public",
                table: "orders",
                column: "storage_code",
                principalSchema: "public",
                principalTable: "storages",
                principalColumn: "code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "order_fulfillments_order_item_id_fk",
                schema: "public",
                table: "order_fulfillments");

            migrationBuilder.DropForeignKey(
                name: "order_fulfillments_sale_content_id_fk",
                schema: "public",
                table: "order_fulfillments");

            migrationBuilder.DropForeignKey(
                name: "orders_storage_code_fk",
                schema: "public",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "orders_storage_code_index",
                schema: "public",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "storage_code",
                schema: "public",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "discounted_price",
                schema: "public",
                table: "order_items");

            migrationBuilder.Sql(
                """
                UPDATE public.orders
                SET fulfillment_status = CASE fulfillment_status
                    WHEN 'None' THEN 'NotAvailable'
                    WHEN 'Partial' THEN 'PartiallyAvailable'
                    WHEN 'Full' THEN 'FullyAvailable'
                    ELSE fulfillment_status
                END;
                """);

            migrationBuilder.RenameColumn(
                name: "quantity",
                schema: "public",
                table: "order_fulfillments",
                newName: "covered_quantity");

            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                schema: "public",
                table: "order_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "order_fulfillments_order_item_id_fk",
                schema: "public",
                table: "order_fulfillments",
                column: "order_item_id",
                principalSchema: "public",
                principalTable: "order_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "order_fulfillments_sale_content_id_fk",
                schema: "public",
                table: "order_fulfillments",
                column: "sale_content_id",
                principalSchema: "public",
                principalTable: "sale_content",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
