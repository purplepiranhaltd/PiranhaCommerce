using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PiranhaCommerce.Web.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class ShippingProviders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The flat price moved into the manual rates: a method with no rates charged its flat price everywhere, which is now one row
            // for every country (*), weight and basket value. Methods that had rates already ignored the flat price.
            migrationBuilder.Sql("INSERT INTO ecom.\"ShippingRate\" (\"Id\", \"ShippingMethodId\", \"CountryCode\", \"ZoneId\", \"MinWeightGrams\", \"MaxWeightGrams\", \"Price\") " +
                "SELECT gen_random_uuid(), m.\"Id\", '*', NULL, 0, NULL, m.\"Price\" FROM ecom.\"ShippingMethod\" m " +
                "WHERE NOT EXISTS (SELECT 1 FROM ecom.\"ShippingRate\" r WHERE r.\"ShippingMethodId\" = m.\"Id\")");

            migrationBuilder.DropColumn(
                name: "Price",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.AddColumn<decimal>(
                name: "MaxGoodsValue",
                schema: "ecom",
                table: "ShippingRate",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinGoodsValue",
                schema: "ecom",
                table: "ShippingRate",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PerKg",
                schema: "ecom",
                table: "ShippingRate",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PercentOfGoods",
                schema: "ecom",
                table: "ShippingRate",
                type: "numeric(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                schema: "ecom",
                table: "ShippingMethod",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "manual");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxGoodsValue",
                schema: "ecom",
                table: "ShippingRate");

            migrationBuilder.DropColumn(
                name: "MinGoodsValue",
                schema: "ecom",
                table: "ShippingRate");

            migrationBuilder.DropColumn(
                name: "PerKg",
                schema: "ecom",
                table: "ShippingRate");

            migrationBuilder.DropColumn(
                name: "PercentOfGoods",
                schema: "ecom",
                table: "ShippingRate");

            migrationBuilder.DropColumn(
                name: "Provider",
                schema: "ecom",
                table: "ShippingMethod");

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                schema: "ecom",
                table: "ShippingMethod",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);
        }
    }
}
