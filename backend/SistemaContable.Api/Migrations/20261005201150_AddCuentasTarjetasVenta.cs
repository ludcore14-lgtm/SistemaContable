using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCuentasTarjetasVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TarjetasGTQ",
                table: "ConfiguracionesVentaContable",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TarjetasUSD",
                table: "ConfiguracionesVentaContable",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TarjetasGTQ",
                table: "ConfiguracionesVentaContable");

            migrationBuilder.DropColumn(
                name: "TarjetasUSD",
                table: "ConfiguracionesVentaContable");
        }
    }
}
