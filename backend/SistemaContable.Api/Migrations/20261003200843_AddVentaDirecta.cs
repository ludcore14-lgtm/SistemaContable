using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddVentaDirecta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_EntregaId",
                table: "PreparacionesFacturaVenta");

            migrationBuilder.AlterColumn<Guid>(
                name: "EntregaId",
                table: "PreparacionesFacturaVenta",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "BodegaNombre",
                table: "PreparacionesFacturaVenta",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Modalidad",
                table: "PreparacionesFacturaVenta",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "DesdeEntrega");

            migrationBuilder.AddColumn<string>(
                name: "MovimientosJson",
                table: "PreparacionesFacturaVenta",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.CreateIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_EntregaId",
                table: "PreparacionesFacturaVenta",
                columns: new[] { "EmpresaId", "EntregaId" },
                unique: true,
                filter: "[EntregaId] IS NOT NULL AND [Estado] <> 'Anulada'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_EntregaId",
                table: "PreparacionesFacturaVenta");

            migrationBuilder.DropColumn(
                name: "BodegaNombre",
                table: "PreparacionesFacturaVenta");

            migrationBuilder.DropColumn(
                name: "Modalidad",
                table: "PreparacionesFacturaVenta");

            migrationBuilder.DropColumn(
                name: "MovimientosJson",
                table: "PreparacionesFacturaVenta");

            migrationBuilder.AlterColumn<Guid>(
                name: "EntregaId",
                table: "PreparacionesFacturaVenta",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_EntregaId",
                table: "PreparacionesFacturaVenta",
                columns: new[] { "EmpresaId", "EntregaId" },
                unique: true,
                filter: "[Estado] <> 'Anulada'");
        }
    }
}
