using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class MovimientosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExistenciasInventario",
                columns: table => new
                {
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExistenciasInventario", x => new { x.EmpresaId, x.ArticuloId, x.BodegaId });
                    table.CheckConstraint("CK_Existencias_NoNegativas", "[Cantidad] >= 0");
                    table.ForeignKey(
                        name: "FK_ExistenciasInventario_Articulos_EmpresaId_ArticuloId",
                        columns: x => new { x.EmpresaId, x.ArticuloId },
                        principalTable: "Articulos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExistenciasInventario_Bodegas_EmpresaId_BodegaId",
                        columns: x => new { x.EmpresaId, x.BodegaId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaOrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BodegaDestinoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SaldoOrigen = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    SaldoDestino = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosInventario", x => x.Id);
                    table.CheckConstraint("CK_Movimientos_Bodegas", "([Tipo] = 'Entrada' AND [BodegaOrigenId] IS NULL AND [BodegaDestinoId] IS NOT NULL) OR ([Tipo] = 'Salida' AND [BodegaOrigenId] IS NOT NULL AND [BodegaDestinoId] IS NULL) OR ([Tipo] = 'Traslado' AND [BodegaOrigenId] IS NOT NULL AND [BodegaDestinoId] IS NOT NULL AND [BodegaOrigenId] <> [BodegaDestinoId])");
                    table.CheckConstraint("CK_Movimientos_Cantidad", "[Cantidad] > 0");
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Articulos_EmpresaId_ArticuloId",
                        columns: x => new { x.EmpresaId, x.ArticuloId },
                        principalTable: "Articulos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Bodegas_EmpresaId_BodegaDestinoId",
                        columns: x => new { x.EmpresaId, x.BodegaDestinoId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Bodegas_EmpresaId_BodegaOrigenId",
                        columns: x => new { x.EmpresaId, x.BodegaOrigenId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosInventario_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExistenciasInventario_EmpresaId_BodegaId",
                table: "ExistenciasInventario",
                columns: new[] { "EmpresaId", "BodegaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_EmpresaId_ArticuloId_Numero",
                table: "MovimientosInventario",
                columns: new[] { "EmpresaId", "ArticuloId", "Numero" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_EmpresaId_BodegaDestinoId",
                table: "MovimientosInventario",
                columns: new[] { "EmpresaId", "BodegaDestinoId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_EmpresaId_BodegaOrigenId",
                table: "MovimientosInventario",
                columns: new[] { "EmpresaId", "BodegaOrigenId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_EmpresaId_SolicitudId",
                table: "MovimientosInventario",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_Numero",
                table: "MovimientosInventario",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosInventario_UsuarioId",
                table: "MovimientosInventario",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExistenciasInventario");

            migrationBuilder.DropTable(
                name: "MovimientosInventario");
        }
    }
}
