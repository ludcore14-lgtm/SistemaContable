using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegracionContableInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AsientosInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DocumentoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VariacionValor = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ImporteContable = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorBaseFinal = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsientosInventario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AsientosInventario_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsientosInventario_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IntegracionesInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    InventarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntradaGtqId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntradaUsdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SalidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PositivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NegativoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AperturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValorApertura = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorBase = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntegracionesInventario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_AperturaId",
                        column: x => x.AperturaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_EntradaGtqId",
                        column: x => x.EntradaGtqId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_EntradaUsdId",
                        column: x => x.EntradaUsdId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_InventarioId",
                        column: x => x.InventarioId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_NegativoId",
                        column: x => x.NegativoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_PositivoId",
                        column: x => x.PositivoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_CuentasContables_SalidaId",
                        column: x => x.SalidaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IntegracionesInventario_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AsientosInventario_AsientoId",
                table: "AsientosInventario",
                column: "AsientoId",
                unique: true,
                filter: "[AsientoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AsientosInventario_EmpresaId_Origen_DocumentoId",
                table: "AsientosInventario",
                columns: new[] { "EmpresaId", "Origen", "DocumentoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_AperturaId",
                table: "IntegracionesInventario",
                column: "AperturaId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_EmpresaId",
                table: "IntegracionesInventario",
                column: "EmpresaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_EntradaGtqId",
                table: "IntegracionesInventario",
                column: "EntradaGtqId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_EntradaUsdId",
                table: "IntegracionesInventario",
                column: "EntradaUsdId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_InventarioId",
                table: "IntegracionesInventario",
                column: "InventarioId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_NegativoId",
                table: "IntegracionesInventario",
                column: "NegativoId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_PositivoId",
                table: "IntegracionesInventario",
                column: "PositivoId");

            migrationBuilder.CreateIndex(
                name: "IX_IntegracionesInventario_SalidaId",
                table: "IntegracionesInventario",
                column: "SalidaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM IntegracionesInventario) OR EXISTS (SELECT 1 FROM AsientosInventario) THROW 51005, 'No se puede eliminar una integración contable con auditoría.', 1;");
            migrationBuilder.DropTable(
                name: "AsientosInventario");

            migrationBuilder.DropTable(
                name: "IntegracionesInventario");
        }
    }
}
