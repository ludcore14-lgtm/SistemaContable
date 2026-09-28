using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNotasCreditoCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotasCreditoCompra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaDocumento = table.Column<DateOnly>(type: "date", nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Neto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Iva = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetoGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IvaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotasCreditoCompra", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotasCreditoCompra_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotasCreditoCompra_FacturasCompra_EmpresaId_FacturaId",
                        columns: x => new { x.EmpresaId, x.FacturaId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotasCreditoCompra_Proveedores_EmpresaId_ProveedorId",
                        columns: x => new { x.EmpresaId, x.ProveedorId },
                        principalTable: "Proveedores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LineasNotaCreditoCompra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NotaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineaFacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Neto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasNotaCreditoCompra", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasNotaCreditoCompra_LineasFacturaCompra_LineaFacturaId",
                        column: x => x.LineaFacturaId,
                        principalTable: "LineasFacturaCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasNotaCreditoCompra_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasNotaCreditoCompra_NotasCreditoCompra_NotaId",
                        column: x => x.NotaId,
                        principalTable: "NotasCreditoCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LineasNotaCreditoCompra_LineaFacturaId",
                table: "LineasNotaCreditoCompra",
                column: "LineaFacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_LineasNotaCreditoCompra_MovimientoId",
                table: "LineasNotaCreditoCompra",
                column: "MovimientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LineasNotaCreditoCompra_NotaId_LineaFacturaId",
                table: "LineasNotaCreditoCompra",
                columns: new[] { "NotaId", "LineaFacturaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotasCreditoCompra_AsientoId",
                table: "NotasCreditoCompra",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotasCreditoCompra_EmpresaId_FacturaId",
                table: "NotasCreditoCompra",
                columns: new[] { "EmpresaId", "FacturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_NotasCreditoCompra_EmpresaId_ProveedorId_Serie_Numero",
                table: "NotasCreditoCompra",
                columns: new[] { "EmpresaId", "ProveedorId", "Serie", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotasCreditoCompra_EmpresaId_SolicitudId",
                table: "NotasCreditoCompra",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM NotasCreditoCompra) THROW 51013, 'Hay notas registradas; no se puede eliminar su auditoría.', 1;");
            migrationBuilder.DropTable(
                name: "LineasNotaCreditoCompra");

            migrationBuilder.DropTable(
                name: "NotasCreditoCompra");
        }
    }
}
