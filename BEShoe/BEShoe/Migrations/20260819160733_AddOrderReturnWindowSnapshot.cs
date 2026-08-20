using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddOrderReturnWindowSnapshot : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReturnWindowDays",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.CreateTable(
                name: "ReturnPolicies",
                columns: table => new
                {
                    ReturnPolicy_Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnWindowDays = table.Column<int>(type: "int", nullable: false, defaultValue: 5),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnPolicies", x => x.ReturnPolicy_Id);
                    table.CheckConstraint("CK_ReturnPolicy_ReturnWindowDays", "[ReturnWindowDays] >= 1 AND [ReturnWindowDays] <= 365");
                });

            migrationBuilder.InsertData(
                table: "ReturnPolicies",
                columns: new[] { "ReturnPolicy_Id", "ReturnWindowDays", "UpdatedAt" },
                values: new object[] { 1, 5, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified) });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Order_ReturnWindowDays",
                table: "Orders",
                sql: "[ReturnWindowDays] >= 1 AND [ReturnWindowDays] <= 365");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReturnPolicies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Order_ReturnWindowDays",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ReturnWindowDays",
                table: "Orders");
        }
    }
}
