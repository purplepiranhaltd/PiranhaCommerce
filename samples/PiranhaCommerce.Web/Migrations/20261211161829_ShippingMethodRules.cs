using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PiranhaCommerce.Web.Migrations
{
    /// <inheritdoc />
    public partial class ShippingMethodRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaxGoodsValue",
                schema: "ecom",
                table: "ShippingMethod",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxWeightGrams",
                schema: "ecom",
                table: "ShippingMethod",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinGoodsValue",
                schema: "ecom",
                table: "ShippingMethod",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinWeightGrams",
                schema: "ecom",
                table: "ShippingMethod",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OptionGroup",
                schema: "ecom",
                table: "ShippingMethod",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ShippingMethodCountry",
                schema: "ecom",
                columns: table => new
                {
                    MethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CountryCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingMethodCountry", x => new { x.MethodId, x.CountryCode });
                    table.ForeignKey(
                        name: "FK_ShippingMethodCountry_ShippingMethod_MethodId",
                        column: x => x.MethodId,
                        principalSchema: "ecom",
                        principalTable: "ShippingMethod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShippingMethodExcludedCategory",
                schema: "ecom",
                columns: table => new
                {
                    MethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingMethodExcludedCategory", x => new { x.MethodId, x.CategoryId });
                    table.ForeignKey(
                        name: "FK_ShippingMethodExcludedCategory_Category_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "catalog",
                        principalTable: "Category",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShippingMethodExcludedCategory_ShippingMethod_MethodId",
                        column: x => x.MethodId,
                        principalSchema: "ecom",
                        principalTable: "ShippingMethod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShippingMethodExcludedProduct",
                schema: "ecom",
                columns: table => new
                {
                    MethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingMethodExcludedProduct", x => new { x.MethodId, x.ProductId });
                    table.ForeignKey(
                        name: "FK_ShippingMethodExcludedProduct_Product_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "catalog",
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShippingMethodExcludedProduct_ShippingMethod_MethodId",
                        column: x => x.MethodId,
                        principalSchema: "ecom",
                        principalTable: "ShippingMethod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ShippingMethodZone",
                schema: "ecom",
                columns: table => new
                {
                    MethodId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShippingMethodZone", x => new { x.MethodId, x.ZoneId });
                    table.ForeignKey(
                        name: "FK_ShippingMethodZone_ShippingMethod_MethodId",
                        column: x => x.MethodId,
                        principalSchema: "ecom",
                        principalTable: "ShippingMethod",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShippingMethodZone_ShippingZone_ZoneId",
                        column: x => x.ZoneId,
                        principalSchema: "ecom",
                        principalTable: "ShippingZone",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethod_CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod",
                column: "CustomerGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodExcludedCategory_CategoryId",
                schema: "ecom",
                table: "ShippingMethodExcludedCategory",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodExcludedProduct_ProductId",
                schema: "ecom",
                table: "ShippingMethodExcludedProduct",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ShippingMethodZone_ZoneId",
                schema: "ecom",
                table: "ShippingMethodZone",
                column: "ZoneId");

            migrationBuilder.AddForeignKey(
                name: "FK_ShippingMethod_CustomerGroup_CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod",
                column: "CustomerGroupId",
                principalSchema: "customer",
                principalTable: "CustomerGroup",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShippingMethod_CustomerGroup_CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropTable(
                name: "ShippingMethodCountry",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "ShippingMethodExcludedCategory",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "ShippingMethodExcludedProduct",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "ShippingMethodZone",
                schema: "ecom");

            migrationBuilder.DropIndex(
                name: "IX_ShippingMethod_CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "CustomerGroupId",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "MaxGoodsValue",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "MaxWeightGrams",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "MinGoodsValue",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "MinWeightGrams",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.DropColumn(
                name: "OptionGroup",
                schema: "ecom",
                table: "ShippingMethod");
        }
    }
}
