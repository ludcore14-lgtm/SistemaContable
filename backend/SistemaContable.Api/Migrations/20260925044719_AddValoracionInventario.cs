using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddValoracionInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ValoracionesInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CantidadApertura = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    MonedaDocumento = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CostoDocumento = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CostoApertura = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CantidadValorada = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValoracionesInventario", x => x.Id);
                    table.CheckConstraint("CK_Valoracion_Saldos", "[CantidadValorada] >= 0 AND [ValorTotal] >= 0 AND [CostoApertura] >= 0");
                    table.ForeignKey(
                        name: "FK_ValoracionesInventario_Articulos_EmpresaId_ArticuloId",
                        columns: x => new { x.EmpresaId, x.ArticuloId },
                        principalTable: "Articulos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ValoracionesInventario_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CostosMovimientosInventario",
                columns: table => new
                {
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValoracionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CostoEntrada = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    MonedaDocumento = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CostoDocumento = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    CostoAplicado = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    ValorMovimiento = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false),
                    CantidadFinal = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    ValorFinal = table.Column<decimal>(type: "decimal(28,8)", precision: 28, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostosMovimientosInventario", x => x.MovimientoId);
                    table.ForeignKey(
                        name: "FK_CostosMovimientosInventario_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CostosMovimientosInventario_ValoracionesInventario_ValoracionId",
                        column: x => x.ValoracionId,
                        principalTable: "ValoracionesInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CostosMovimientosInventario_ValoracionId",
                table: "CostosMovimientosInventario",
                column: "ValoracionId");

            migrationBuilder.CreateIndex(
                name: "IX_ValoracionesInventario_EmpresaId_ArticuloId",
                table: "ValoracionesInventario",
                columns: new[] { "EmpresaId", "ArticuloId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValoracionesInventario_EmpresaId_SolicitudId",
                table: "ValoracionesInventario",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValoracionesInventario_UsuarioId",
                table: "ValoracionesInventario",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM ValoracionesInventario) OR EXISTS (SELECT 1 FROM CostosMovimientosInventario) THROW 51002, 'No se puede revertir la valoración porque contiene auditoría registrada.', 1;");
            migrationBuilder.DropTable(
                name: "CostosMovimientosInventario");

            migrationBuilder.DropTable(
                name: "ValoracionesInventario");
        }
    }
}
