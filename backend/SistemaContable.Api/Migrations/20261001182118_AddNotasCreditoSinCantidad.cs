using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNotasCreditoSinCantidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LineasNotaCreditoCompra_MovimientoId",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.AddColumn<Guid>(
                name: "CuentaBonificacionId",
                table: "NotasCreditoCompra",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tratamiento",
                table: "NotasCreditoCompra",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Devolucion");

            migrationBuilder.AlterColumn<Guid>(
                name: "MovimientoId",
                table: "LineasNotaCreditoCompra",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<decimal>(
                name: "CantidadValorada",
                table: "LineasNotaCreditoCompra",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReduccionInventarioGtq",
                table: "LineasNotaCreditoCompra",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorAnterior",
                table: "LineasNotaCreditoCompra",
                type: "decimal(28,8)",
                precision: 28,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ValorNuevo",
                table: "LineasNotaCreditoCompra",
                type: "decimal(28,8)",
                precision: 28,
                scale: 8,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotasCreditoCompra_CuentaBonificacionId",
                table: "NotasCreditoCompra",
                column: "CuentaBonificacionId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasNotaCreditoCompra_MovimientoId",
                table: "LineasNotaCreditoCompra",
                column: "MovimientoId",
                unique: true,
                filter: "[MovimientoId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_NotasCreditoCompra_CuentasContables_CuentaBonificacionId",
                table: "NotasCreditoCompra",
                column: "CuentaBonificacionId",
                principalTable: "CuentasContables",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM NotasCreditoCompra WHERE Tratamiento <> 'Devolucion') THROW 51014, 'Hay notas sin cantidad; conserve su auditoría.', 1;");
            migrationBuilder.DropForeignKey(
                name: "FK_NotasCreditoCompra_CuentasContables_CuentaBonificacionId",
                table: "NotasCreditoCompra");

            migrationBuilder.DropIndex(
                name: "IX_NotasCreditoCompra_CuentaBonificacionId",
                table: "NotasCreditoCompra");

            migrationBuilder.DropIndex(
                name: "IX_LineasNotaCreditoCompra_MovimientoId",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.DropColumn(
                name: "CuentaBonificacionId",
                table: "NotasCreditoCompra");

            migrationBuilder.DropColumn(
                name: "Tratamiento",
                table: "NotasCreditoCompra");

            migrationBuilder.DropColumn(
                name: "CantidadValorada",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.DropColumn(
                name: "ReduccionInventarioGtq",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.DropColumn(
                name: "ValorAnterior",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.DropColumn(
                name: "ValorNuevo",
                table: "LineasNotaCreditoCompra");

            migrationBuilder.AlterColumn<Guid>(
                name: "MovimientoId",
                table: "LineasNotaCreditoCompra",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LineasNotaCreditoCompra_MovimientoId",
                table: "LineasNotaCreditoCompra",
                column: "MovimientoId",
                unique: true);
        }
    }
}
