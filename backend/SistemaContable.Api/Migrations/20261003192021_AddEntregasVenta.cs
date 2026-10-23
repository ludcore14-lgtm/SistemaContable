using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEntregasVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntregasVenta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OrdenNumero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BodegaNombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    DatosJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntregasVenta", x => x.Id);
                    table.UniqueConstraint("AK_EntregasVenta_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_EntregasVenta_Bodegas_EmpresaId_BodegaId",
                        columns: x => new { x.EmpresaId, x.BodegaId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregasVenta_DocumentosVenta_EmpresaId_OrdenId",
                        columns: x => new { x.EmpresaId, x.OrdenId },
                        principalTable: "DocumentosVenta",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregasVenta_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregasVenta_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LineasEntregaVenta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntregaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineaOrden = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasEntregaVenta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasEntregaVenta_EntregasVenta_EntregaId",
                        column: x => x.EntregaId,
                        principalTable: "EntregasVenta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasEntregaVenta_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EntregasVenta_EmpresaId_BodegaId",
                table: "EntregasVenta",
                columns: new[] { "EmpresaId", "BodegaId" });

            migrationBuilder.CreateIndex(
                name: "IX_EntregasVenta_EmpresaId_Numero",
                table: "EntregasVenta",
                columns: new[] { "EmpresaId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntregasVenta_EmpresaId_OrdenId",
                table: "EntregasVenta",
                columns: new[] { "EmpresaId", "OrdenId" });

            migrationBuilder.CreateIndex(
                name: "IX_EntregasVenta_EmpresaId_SolicitudId",
                table: "EntregasVenta",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntregasVenta_UsuarioId",
                table: "EntregasVenta",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasEntregaVenta_EntregaId_LineaOrden",
                table: "LineasEntregaVenta",
                columns: new[] { "EntregaId", "LineaOrden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LineasEntregaVenta_MovimientoId",
                table: "LineasEntregaVenta",
                column: "MovimientoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LineasEntregaVenta");

            migrationBuilder.DropTable(
                name: "EntregasVenta");
        }
    }
}
