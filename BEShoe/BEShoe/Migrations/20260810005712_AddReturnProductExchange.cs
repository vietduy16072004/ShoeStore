using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddReturnProductExchange : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReplacementProductDetail_Id",
                table: "ReturnRequestItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacementQuantity",
                table: "ReturnRequestItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ReplacementStockDeducted",
                table: "ReturnRequestItems",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Resolution",
                table: "ReturnRequestItems",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequestItems_ReplacementProductDetail_Id",
                table: "ReturnRequestItems",
                column: "ReplacementProductDetail_Id");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReturnRequestItem_ReplacementQuantity",
                table: "ReturnRequestItems",
                sql: "[ReplacementQuantity] >= 0 AND [ReplacementQuantity] <= [ApprovedQuantity]");

            migrationBuilder.AddForeignKey(
                name: "FK_ReturnRequestItems_ProductDetails_ReplacementProductDetail_Id",
                table: "ReturnRequestItems",
                column: "ReplacementProductDetail_Id",
                principalTable: "ProductDetails",
                principalColumn: "ProductDetail_Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReturnRequestItems_ProductDetails_ReplacementProductDetail_Id",
                table: "ReturnRequestItems");

            migrationBuilder.DropIndex(
                name: "IX_ReturnRequestItems_ReplacementProductDetail_Id",
                table: "ReturnRequestItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ReturnRequestItem_ReplacementQuantity",
                table: "ReturnRequestItems");

            migrationBuilder.DropColumn(
                name: "ReplacementProductDetail_Id",
                table: "ReturnRequestItems");

            migrationBuilder.DropColumn(
                name: "ReplacementQuantity",
                table: "ReturnRequestItems");

            migrationBuilder.DropColumn(
                name: "ReplacementStockDeducted",
                table: "ReturnRequestItems");

            migrationBuilder.DropColumn(
                name: "Resolution",
                table: "ReturnRequestItems");
        }
    }
}
