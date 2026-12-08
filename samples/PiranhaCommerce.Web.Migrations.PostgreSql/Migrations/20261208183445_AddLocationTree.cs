using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PiranhaCommerce.Web.Migrations.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationTree : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HoldsStock",
                schema: "catalog",
                table: "StockLocation",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                schema: "catalog",
                table: "StockLocation",
                type: "uuid",
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "catalog",
                table: "StockLocation",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "HoldsStock", "ParentId" },
                values: new object[] { true, null });

            migrationBuilder.CreateIndex(
                name: "IX_StockLocation_ParentId",
                schema: "catalog",
                table: "StockLocation",
                column: "ParentId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockLocation_StockLocation_ParentId",
                schema: "catalog",
                table: "StockLocation",
                column: "ParentId",
                principalSchema: "catalog",
                principalTable: "StockLocation",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockLocation_StockLocation_ParentId",
                schema: "catalog",
                table: "StockLocation");

            migrationBuilder.DropIndex(
                name: "IX_StockLocation_ParentId",
                schema: "catalog",
                table: "StockLocation");

            migrationBuilder.DropColumn(
                name: "HoldsStock",
                schema: "catalog",
                table: "StockLocation");

            migrationBuilder.DropColumn(
                name: "ParentId",
                schema: "catalog",
                table: "StockLocation");
        }
    }
}
