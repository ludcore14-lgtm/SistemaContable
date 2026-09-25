using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCorreccionesCostosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CorreccionesCostosInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoNumero = table.Column<long>(type: "bigint", nullable: false),
                    ValoracionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreccionAnteriorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CantidadEntrada = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    CantidadValorada = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    CostoAnterior = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    CostoNuevo = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorEntradaAnterior = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorEntradaNuevo = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    Diferencia = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorAnterior = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorNuevo = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    PromedioAnterior = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    PromedioNuevo = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    MonedaDocumento = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CostoDocumento = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorreccionesCostosInventario", x => x.Id);
                    table.CheckConstraint("CK_CorreccionCosto_Valores", "[CantidadEntrada] > 0 AND [CantidadValorada] > 0 AND [CostoNuevo] >= 0 AND [ValorNuevo] >= 0");
                    table.ForeignKey(
                        name: "FK_CorreccionesCostosInventario_CorreccionesCostosInventario_CorreccionAnteriorId",
                        column: x => x.CorreccionAnteriorId,
                        principalTable: "CorreccionesCostosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorreccionesCostosInventario_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorreccionesCostosInventario_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorreccionesCostosInventario_ValoracionesInventario_ValoracionId",
                        column: x => x.ValoracionId,
                        principalTable: "ValoracionesInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CorreccionesCostosInventario_CorreccionAnteriorId",
                table: "CorreccionesCostosInventario",
                column: "CorreccionAnteriorId");

            migrationBuilder.CreateIndex(
                name: "IX_CorreccionesCostosInventario_EmpresaId_SolicitudId",
                table: "CorreccionesCostosInventario",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CorreccionesCostosInventario_MovimientoId_Numero",
                table: "CorreccionesCostosInventario",
                columns: new[] { "MovimientoId", "Numero" });

            migrationBuilder.CreateIndex(
                name: "IX_CorreccionesCostosInventario_UsuarioId",
                table: "CorreccionesCostosInventario",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CorreccionesCostosInventario_ValoracionId",
                table: "CorreccionesCostosInventario",
                column: "ValoracionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM CorreccionesCostosInventario) THROW 51003, 'No se puede eliminar la auditoría de correcciones de costos.', 1;");
            migrationBuilder.DropTable(
                name: "CorreccionesCostosInventario");
        }
    }
}
