using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BEShoe.Migrations
{
    public partial class AddReturnAndWarrantyManagement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReturnWindowDays",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<int>(
                name: "WarrantyMonths",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 6);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveredAt",
                table: "Orders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReturnRequests",
                columns: table => new
                {
                    ReturnRequest_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Order_Id = table.Column<long>(type: "bigint", nullable: false),
                    User_Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CustomerNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RefundAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RefundMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RefundTransactionCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnRequests", x => x.ReturnRequest_Id);
                    table.ForeignKey(
                        name: "FK_ReturnRequests_Orders_Order_Id",
                        column: x => x.Order_Id,
                        principalTable: "Orders",
                        principalColumn: "Order_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnRequests_Users_User_Id",
                        column: x => x.User_Id,
                        principalTable: "Users",
                        principalColumn: "User_Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WarrantyRequests",
                columns: table => new
                {
                    WarrantyRequest_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Order_Id = table.Column<long>(type: "bigint", nullable: false),
                    User_Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CustomerNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarrantyRequests", x => x.WarrantyRequest_Id);
                    table.ForeignKey(
                        name: "FK_WarrantyRequests_Orders_Order_Id",
                        column: x => x.Order_Id,
                        principalTable: "Orders",
                        principalColumn: "Order_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarrantyRequests_Users_User_Id",
                        column: x => x.User_Id,
                        principalTable: "Users",
                        principalColumn: "User_Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReturnRequestImages",
                columns: table => new
                {
                    ReturnRequestImage_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnRequest_Id = table.Column<long>(type: "bigint", nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnRequestImages", x => x.ReturnRequestImage_Id);
                    table.ForeignKey(
                        name: "FK_ReturnRequestImages_ReturnRequests_ReturnRequest_Id",
                        column: x => x.ReturnRequest_Id,
                        principalTable: "ReturnRequests",
                        principalColumn: "ReturnRequest_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReturnRequestItems",
                columns: table => new
                {
                    ReturnRequestItem_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnRequest_Id = table.Column<long>(type: "bigint", nullable: false),
                    OrderDetail_Id = table.Column<int>(type: "int", nullable: false),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    ApprovedQuantity = table.Column<int>(type: "int", nullable: false),
                    RestockQuantity = table.Column<int>(type: "int", nullable: false),
                    RefundAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StockRestored = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnRequestItems", x => x.ReturnRequestItem_Id);
                    table.CheckConstraint("CK_ReturnRequestItem_ApprovedQuantity", "[ApprovedQuantity] >= 0 AND [ApprovedQuantity] <= [RequestedQuantity]");
                    table.CheckConstraint("CK_ReturnRequestItem_RequestedQuantity", "[RequestedQuantity] > 0");
                    table.CheckConstraint("CK_ReturnRequestItem_RestockQuantity", "[RestockQuantity] >= 0 AND [RestockQuantity] <= [ApprovedQuantity]");
                    table.ForeignKey(
                        name: "FK_ReturnRequestItems_OrderDetails_OrderDetail_Id",
                        column: x => x.OrderDetail_Id,
                        principalTable: "OrderDetails",
                        principalColumn: "OrderDetail_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequest_Id",
                        column: x => x.ReturnRequest_Id,
                        principalTable: "ReturnRequests",
                        principalColumn: "ReturnRequest_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WarrantyRequestImages",
                columns: table => new
                {
                    WarrantyRequestImage_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarrantyRequest_Id = table.Column<long>(type: "bigint", nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarrantyRequestImages", x => x.WarrantyRequestImage_Id);
                    table.ForeignKey(
                        name: "FK_WarrantyRequestImages_WarrantyRequests_WarrantyRequest_Id",
                        column: x => x.WarrantyRequest_Id,
                        principalTable: "WarrantyRequests",
                        principalColumn: "WarrantyRequest_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WarrantyRequestItems",
                columns: table => new
                {
                    WarrantyRequestItem_Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WarrantyRequest_Id = table.Column<long>(type: "bigint", nullable: false),
                    OrderDetail_Id = table.Column<int>(type: "int", nullable: false),
                    RequestedQuantity = table.Column<int>(type: "int", nullable: false),
                    ApprovedQuantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Resolution = table.Column<int>(type: "int", nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReplacementProductDetail_Id = table.Column<int>(type: "int", nullable: true),
                    ReplacementQuantity = table.Column<int>(type: "int", nullable: false),
                    ReplacementStockDeducted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WarrantyRequestItems", x => x.WarrantyRequestItem_Id);
                    table.CheckConstraint("CK_WarrantyRequestItem_ApprovedQuantity", "[ApprovedQuantity] >= 0 AND [ApprovedQuantity] <= [RequestedQuantity]");
                    table.CheckConstraint("CK_WarrantyRequestItem_ReplacementQuantity", "[ReplacementQuantity] >= 0 AND [ReplacementQuantity] <= [ApprovedQuantity]");
                    table.CheckConstraint("CK_WarrantyRequestItem_RequestedQuantity", "[RequestedQuantity] > 0");
                    table.ForeignKey(
                        name: "FK_WarrantyRequestItems_OrderDetails_OrderDetail_Id",
                        column: x => x.OrderDetail_Id,
                        principalTable: "OrderDetails",
                        principalColumn: "OrderDetail_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarrantyRequestItems_ProductDetails_ReplacementProductDetail_Id",
                        column: x => x.ReplacementProductDetail_Id,
                        principalTable: "ProductDetails",
                        principalColumn: "ProductDetail_Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WarrantyRequestItems_WarrantyRequests_WarrantyRequest_Id",
                        column: x => x.WarrantyRequest_Id,
                        principalTable: "WarrantyRequests",
                        principalColumn: "WarrantyRequest_Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_ReturnWindowDays",
                table: "Products",
                sql: "[ReturnWindowDays] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Product_WarrantyMonths",
                table: "Products",
                sql: "[WarrantyMonths] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequestImages_ReturnRequest_Id",
                table: "ReturnRequestImages",
                column: "ReturnRequest_Id");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequestItems_OrderDetail_Id",
                table: "ReturnRequestItems",
                column: "OrderDetail_Id");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequestItems_ReturnRequest_Id_OrderDetail_Id",
                table: "ReturnRequestItems",
                columns: new[] { "ReturnRequest_Id", "OrderDetail_Id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequests_Order_Id_Status",
                table: "ReturnRequests",
                columns: new[] { "Order_Id", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ReturnRequests_User_Id_Status",
                table: "ReturnRequests",
                columns: new[] { "User_Id", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequestImages_WarrantyRequest_Id",
                table: "WarrantyRequestImages",
                column: "WarrantyRequest_Id");

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequestItems_OrderDetail_Id",
                table: "WarrantyRequestItems",
                column: "OrderDetail_Id");

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequestItems_ReplacementProductDetail_Id",
                table: "WarrantyRequestItems",
                column: "ReplacementProductDetail_Id");

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequestItems_WarrantyRequest_Id_OrderDetail_Id",
                table: "WarrantyRequestItems",
                columns: new[] { "WarrantyRequest_Id", "OrderDetail_Id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequests_Order_Id_Status",
                table: "WarrantyRequests",
                columns: new[] { "Order_Id", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WarrantyRequests_User_Id_Status",
                table: "WarrantyRequests",
                columns: new[] { "User_Id", "Status" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReturnRequestImages");

            migrationBuilder.DropTable(
                name: "ReturnRequestItems");

            migrationBuilder.DropTable(
                name: "WarrantyRequestImages");

            migrationBuilder.DropTable(
                name: "WarrantyRequestItems");

            migrationBuilder.DropTable(
                name: "ReturnRequests");

            migrationBuilder.DropTable(
                name: "WarrantyRequests");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_ReturnWindowDays",
                table: "Products");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Product_WarrantyMonths",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ReturnWindowDays",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "WarrantyMonths",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DeliveredAt",
                table: "Orders");
        }
    }
}
