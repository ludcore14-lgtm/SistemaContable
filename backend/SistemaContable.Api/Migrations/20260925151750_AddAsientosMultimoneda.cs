using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAsientosMultimoneda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DebeOriginal",
                table: "DetallesAsiento",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "HaberOriginal",
                table: "DetallesAsiento",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaTipoCambio",
                table: "AsientosContables",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FuenteTipoCambio",
                table: "AsientosContables",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Moneda base");

            migrationBuilder.AddColumn<string>(
                name: "Moneda",
                table: "AsientosContables",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "GTQ");

            migrationBuilder.AddColumn<decimal>(
                name: "TipoCambio",
                table: "AsientosContables",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);
            migrationBuilder.Sql("UPDATE DetallesAsiento SET DebeOriginal=Debe, HaberOriginal=Haber; UPDATE AsientosContables SET FechaTipoCambio=Fecha;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM AsientosContables WHERE Moneda <> 'GTQ' OR TipoCambio <> 1) THROW 51004, 'No se puede eliminar la información multimoneda registrada.', 1;");
            migrationBuilder.DropColumn(
                name: "DebeOriginal",
                table: "DetallesAsiento");

            migrationBuilder.DropColumn(
                name: "HaberOriginal",
                table: "DetallesAsiento");

            migrationBuilder.DropColumn(
                name: "FechaTipoCambio",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "FuenteTipoCambio",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "Moneda",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "TipoCambio",
                table: "AsientosContables");
        }
    }
}
