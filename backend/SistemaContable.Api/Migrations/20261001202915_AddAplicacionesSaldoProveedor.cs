using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAplicacionesSaldoProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_NotasCreditoCompra_EmpresaId_Id",
                table: "NotasCreditoCompra",
                columns: new[] { "EmpresaId", "Id" });

            migrationBuilder.CreateTable(
                name: "AplicacionesSaldoProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NotaCreditoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaOrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaDestinoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionesSaldoProveedor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AplicacionesSaldoProveedor_FacturasCompra_EmpresaId_FacturaDestinoId",
                        columns: x => new { x.EmpresaId, x.FacturaDestinoId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSaldoProveedor_FacturasCompra_EmpresaId_FacturaOrigenId",
                        columns: x => new { x.EmpresaId, x.FacturaOrigenId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSaldoProveedor_NotasCreditoCompra_EmpresaId_NotaCreditoId",
                        columns: x => new { x.EmpresaId, x.NotaCreditoId },
                        principalTable: "NotasCreditoCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesSaldoProveedor_Proveedores_EmpresaId_ProveedorId",
                        columns: x => new { x.EmpresaId, x.ProveedorId },
                        principalTable: "Proveedores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSaldoProveedor_EmpresaId_FacturaDestinoId",
                table: "AplicacionesSaldoProveedor",
                columns: new[] { "EmpresaId", "FacturaDestinoId" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSaldoProveedor_EmpresaId_FacturaOrigenId",
                table: "AplicacionesSaldoProveedor",
                columns: new[] { "EmpresaId", "FacturaOrigenId" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSaldoProveedor_EmpresaId_NotaCreditoId",
                table: "AplicacionesSaldoProveedor",
                columns: new[] { "EmpresaId", "NotaCreditoId" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSaldoProveedor_EmpresaId_ProveedorId",
                table: "AplicacionesSaldoProveedor",
                columns: new[] { "EmpresaId", "ProveedorId" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesSaldoProveedor_EmpresaId_SolicitudId",
                table: "AplicacionesSaldoProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionesSaldoProveedor");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_NotasCreditoCompra_EmpresaId_Id",
                table: "NotasCreditoCompra");
        }
    }
}
