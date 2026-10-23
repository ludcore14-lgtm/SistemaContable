using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDepreciacionActivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContabilidadesActivos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCapitalizacion = table.Column<DateOnly>(type: "date", nullable: false),
                    InicioDepreciacion = table.Column<DateOnly>(type: "date", nullable: false),
                    VidaMeses = table.Column<int>(type: "int", nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Residual = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Acumulada = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuentaActivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaAcumuladaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaGastoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaGananciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaPerdidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UltimoMes = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaBaja = table.Column<DateOnly>(type: "date", nullable: true),
                    Baja = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContabilidadesActivos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_ActivosFijos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "ActivosFijos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_Bodegas_BodegaId",
                        column: x => x.BodegaId,
                        principalTable: "Bodegas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_CuentasContables_CuentaActivoId",
                        column: x => x.CuentaActivoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_CuentasContables_CuentaAcumuladaId",
                        column: x => x.CuentaAcumuladaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_CuentasContables_CuentaGananciaId",
                        column: x => x.CuentaGananciaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_CuentasContables_CuentaGastoId",
                        column: x => x.CuentaGastoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_CuentasContables_CuentaPerdidaId",
                        column: x => x.CuentaPerdidaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ContabilidadesActivos_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperacionesContablesActivos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActivoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperacionesContablesActivos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OperacionesContablesActivos_ActivosFijos_ActivoId",
                        column: x => x.ActivoId,
                        principalTable: "ActivosFijos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesContablesActivos_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionesContablesActivos_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_ActivoId",
                table: "ContabilidadesActivos",
                column: "ActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_BodegaId",
                table: "ContabilidadesActivos",
                column: "BodegaId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_CuentaActivoId",
                table: "ContabilidadesActivos",
                column: "CuentaActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_CuentaAcumuladaId",
                table: "ContabilidadesActivos",
                column: "CuentaAcumuladaId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_CuentaGananciaId",
                table: "ContabilidadesActivos",
                column: "CuentaGananciaId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_CuentaGastoId",
                table: "ContabilidadesActivos",
                column: "CuentaGastoId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_CuentaPerdidaId",
                table: "ContabilidadesActivos",
                column: "CuentaPerdidaId");

            migrationBuilder.CreateIndex(
                name: "IX_ContabilidadesActivos_EmpresaId_ActivoId",
                table: "ContabilidadesActivos",
                columns: new[] { "EmpresaId", "ActivoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesContablesActivos_ActivoId_Fecha",
                table: "OperacionesContablesActivos",
                columns: new[] { "ActivoId", "Fecha" },
                unique: true,
                filter: "[Tipo] = 'Depreciacion'");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesContablesActivos_AsientoId",
                table: "OperacionesContablesActivos",
                column: "AsientoId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesContablesActivos_EmpresaId_SolicitudId",
                table: "OperacionesContablesActivos",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OperacionesContablesActivos_MovimientoId",
                table: "OperacionesContablesActivos",
                column: "MovimientoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS(SELECT 1 FROM OperacionesContablesActivos) THROW 51014, 'No se puede retirar el módulo porque tiene operaciones contables registradas.', 1;");

            migrationBuilder.DropTable(
                name: "ContabilidadesActivos");

            migrationBuilder.DropTable(
                name: "OperacionesContablesActivos");
        }
    }
}
