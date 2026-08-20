using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddVnpayRefundTracking : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TransactionDate",
                table: "VnpayCheckoutSessions",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "VnpayRefundTransactions",
                columns: table => new
                {
                    VnpayRefundTransaction_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Order_Id = table.Column<long>(type: "bigint", nullable: false),
                    RequestId = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MerchantTransactionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    VnpayPaymentTransactionNo = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    VnpayRefundTransactionNo = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ResponseCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    TransactionStatus = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    ResponseMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(245)", maxLength: 245, nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VnpayRefundTransactions", x => x.VnpayRefundTransaction_Id);
                    table.ForeignKey(
                        name: "FK_VnpayRefundTransactions_Orders_Order_Id",
                        column: x => x.Order_Id,
                        principalTable: "Orders",
                        principalColumn: "Order_Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VnpayRefundTransactions_Order_Id",
                table: "VnpayRefundTransactions",
                column: "Order_Id");

            migrationBuilder.CreateIndex(
                name: "IX_VnpayRefundTransactions_RequestId",
                table: "VnpayRefundTransactions",
                column: "RequestId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VnpayRefundTransactions");

            migrationBuilder.DropColumn(
                name: "TransactionDate",
                table: "VnpayCheckoutSessions");
        }
    }
}
