using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddVoucherManagement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "VnpayCheckoutSessions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "VoucherCode",
                table: "VnpayCheckoutSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "VoucherDiscount",
                table: "VnpayCheckoutSessions",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Voucher_Id",
                table: "VnpayCheckoutSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "VoucherCode",
                table: "Orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "VoucherDiscount",
                table: "Orders",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Voucher_Id",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Vouchers",
                columns: table => new
                {
                    Voucher_Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DiscountType = table.Column<int>(type: "int", nullable: false),
                    DiscountValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MaxDiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MinOrderValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsageLimit = table.Column<int>(type: "int", nullable: true),
                    UsageLimitPerUser = table.Column<int>(type: "int", nullable: true),
                    DistributionType = table.Column<int>(type: "int", nullable: false),
                    ShowOnHome = table.Column<bool>(type: "bit", nullable: false),
                    AllowGuest = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vouchers", x => x.Voucher_Id);
                });

            migrationBuilder.CreateTable(
                name: "UserVouchers",
                columns: table => new
                {
                    UserVoucher_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Voucher_Id = table.Column<int>(type: "int", nullable: false),
                    User_Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmailSentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserVouchers", x => x.UserVoucher_Id);
                    table.ForeignKey(
                        name: "FK_UserVouchers_Users_User_Id",
                        column: x => x.User_Id,
                        principalTable: "Users",
                        principalColumn: "User_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserVouchers_Vouchers_Voucher_Id",
                        column: x => x.Voucher_Id,
                        principalTable: "Vouchers",
                        principalColumn: "Voucher_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VoucherUsages",
                columns: table => new
                {
                    VoucherUsage_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Voucher_Id = table.Column<int>(type: "int", nullable: false),
                    Order_Id = table.Column<long>(type: "bigint", nullable: false),
                    User_Id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsReversed = table.Column<bool>(type: "bit", nullable: false),
                    ReversedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoucherUsages", x => x.VoucherUsage_Id);
                    table.ForeignKey(
                        name: "FK_VoucherUsages_Orders_Order_Id",
                        column: x => x.Order_Id,
                        principalTable: "Orders",
                        principalColumn: "Order_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoucherUsages_Users_User_Id",
                        column: x => x.User_Id,
                        principalTable: "Users",
                        principalColumn: "User_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VoucherUsages_Vouchers_Voucher_Id",
                        column: x => x.Voucher_Id,
                        principalTable: "Vouchers",
                        principalColumn: "Voucher_Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VnpayCheckoutSessions_Voucher_Id",
                table: "VnpayCheckoutSessions",
                column: "Voucher_Id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Voucher_Id",
                table: "Orders",
                column: "Voucher_Id");

            migrationBuilder.CreateIndex(
                name: "IX_UserVouchers_User_Id",
                table: "UserVouchers",
                column: "User_Id");

            migrationBuilder.CreateIndex(
                name: "IX_UserVouchers_Voucher_Id_User_Id",
                table: "UserVouchers",
                columns: new[] { "Voucher_Id", "User_Id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vouchers_Code",
                table: "Vouchers",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VoucherUsages_Order_Id",
                table: "VoucherUsages",
                column: "Order_Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VoucherUsages_User_Id",
                table: "VoucherUsages",
                column: "User_Id");

            migrationBuilder.CreateIndex(
                name: "IX_VoucherUsages_Voucher_Id",
                table: "VoucherUsages",
                column: "Voucher_Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Vouchers_Voucher_Id",
                table: "Orders",
                column: "Voucher_Id",
                principalTable: "Vouchers",
                principalColumn: "Voucher_Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_VnpayCheckoutSessions_Vouchers_Voucher_Id",
                table: "VnpayCheckoutSessions",
                column: "Voucher_Id",
                principalTable: "Vouchers",
                principalColumn: "Voucher_Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Vouchers_Voucher_Id",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_VnpayCheckoutSessions_Vouchers_Voucher_Id",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropTable(
                name: "UserVouchers");

            migrationBuilder.DropTable(
                name: "VoucherUsages");

            migrationBuilder.DropTable(
                name: "Vouchers");

            migrationBuilder.DropIndex(
                name: "IX_VnpayCheckoutSessions_Voucher_Id",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Voucher_Id",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropColumn(
                name: "VoucherCode",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropColumn(
                name: "VoucherDiscount",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropColumn(
                name: "Voucher_Id",
                table: "VnpayCheckoutSessions");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "VoucherCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "VoucherDiscount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Voucher_Id",
                table: "Orders");
        }
    }
}
