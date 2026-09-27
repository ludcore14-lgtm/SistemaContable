using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class FacturasConEntradaYFechaContable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConEntradaMercancia",
                table: "FacturasCompra",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaContable",
                table: "FacturasCompra",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));
            migrationBuilder.Sql("UPDATE FacturasCompra SET FechaContable = Fecha;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM FacturasCompra WHERE ConEntradaMercancia = 1 OR FechaContable <> Fecha) THROW 51007, 'Hay facturas con nuevas modalidades o fechas. No se puede eliminar su auditoría.', 1;");
            migrationBuilder.DropColumn(
                name: "ConEntradaMercancia",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "FechaContable",
                table: "FacturasCompra");
        }
    }
}
