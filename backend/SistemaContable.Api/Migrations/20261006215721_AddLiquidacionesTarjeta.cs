using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLiquidacionesTarjeta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LiquidacionesTarjeta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Bruto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Neto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Comision = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Retencion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuentaTarjetasId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaBancoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaComisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuentaRetencionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Anulada = table.Column<bool>(type: "bit", nullable: false),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AnuladaPor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AnuladaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiquidacionesTarjeta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiquidacionesTarjeta_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CobrosLiquidacionTarjeta",
                columns: table => new
                {
                    LiquidacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CobroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CobrosLiquidacionTarjeta", x => new { x.LiquidacionId, x.CobroId });
                    table.ForeignKey(
                        name: "FK_CobrosLiquidacionTarjeta_CobrosVenta_CobroId",
                        column: x => x.CobroId,
                        principalTable: "CobrosVenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobrosLiquidacionTarjeta_LiquidacionesTarjeta_LiquidacionId",
                        column: x => x.LiquidacionId,
                        principalTable: "LiquidacionesTarjeta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CobrosLiquidacionTarjeta_CobroId",
                table: "CobrosLiquidacionTarjeta",
                column: "CobroId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesTarjeta_AsientoId",
                table: "LiquidacionesTarjeta",
                column: "AsientoId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesTarjeta_EmpresaId_Numero",
                table: "LiquidacionesTarjeta",
                columns: new[] { "EmpresaId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesTarjeta_EmpresaId_SolicitudId",
                table: "LiquidacionesTarjeta",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CobrosLiquidacionTarjeta");

            migrationBuilder.DropTable(
                name: "LiquidacionesTarjeta");
        }
    }
}
