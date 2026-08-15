using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddGlobalWarrantyPolicy : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_WarrantyMonths",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WarrantyMonths",
                table: "Products");

            migrationBuilder.AddColumn<int>(
                name: "WarrantyMonths",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.CreateTable(
                name: "WarrantyPolicies",
                columns: table => new
                {
                    WarrantyPolicy_Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarrantyMonths = table.Column<int>(type: "int", nullable: false, defaultValue: 6),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarrantyPolicies", x => x.WarrantyPolicy_Id);
                    table.CheckConstraint("CK_WarrantyPolicy_WarrantyMonths", "[WarrantyMonths] >= 1 AND [WarrantyMonths] <= 12");
                });

            migrationBuilder.InsertData(
                table: "WarrantyPolicies",
                columns: new[] { "WarrantyPolicy_Id", "UpdatedAt", "WarrantyMonths" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 6 });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_WarrantyMonths",
                table: "Orders",
                sql: "[WarrantyMonths] >= 1 AND [WarrantyMonths] <= 12");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WarrantyPolicies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_WarrantyMonths",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "WarrantyMonths",
                table: "Orders");

            migrationBuilder.AddColumn<int>(
                name: "WarrantyMonths",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_WarrantyMonths",
                table: "Products",
                sql: "[WarrantyMonths] >= 0");
        }
    }
}
