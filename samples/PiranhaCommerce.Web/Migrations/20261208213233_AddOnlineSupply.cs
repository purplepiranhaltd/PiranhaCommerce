using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PiranhaCommerce.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddOnlineSupply : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LocationId",
                schema: "ecom",
                table: "Shipment",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrderAllocation",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    QuantityShipped = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderAllocation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderAllocation_OrderLine_OrderLineId",
                        column: x => x.OrderLineId,
                        principalSchema: "ecom",
                        principalTable: "OrderLine",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OrderAllocation_StockLocation_LocationId",
                        column: x => x.LocationId,
                        principalSchema: "catalog",
                        principalTable: "StockLocation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplyLocation",
                schema: "ecom",
                columns: table => new
                {
                    LocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rank = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplyLocation", x => x.LocationId);
                    table.ForeignKey(
                        name: "FK_SupplyLocation_StockLocation_LocationId",
                        column: x => x.LocationId,
                        principalSchema: "catalog",
                        principalTable: "StockLocation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupplySettings",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Rule = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplySettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovement_Reference",
                schema: "catalog",
                table: "StockMovement",
                column: "Reference");

            migrationBuilder.CreateIndex(
                name: "IX_OrderAllocation_LocationId",
                schema: "ecom",
                table: "OrderAllocation",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderAllocation_OrderId",
                schema: "ecom",
                table: "OrderAllocation",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderAllocation_OrderLineId_LocationId",
                schema: "ecom",
                table: "OrderAllocation",
                columns: new[] { "OrderLineId", "LocationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderAllocation",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "SupplyLocation",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "SupplySettings",
                schema: "ecom");

            migrationBuilder.DropIndex(
                name: "IX_StockMovement_Reference",
                schema: "catalog",
                table: "StockMovement");

            migrationBuilder.DropColumn(
                name: "LocationId",
                schema: "ecom",
                table: "Shipment");
        }
    }
}
