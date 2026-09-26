using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFacturasCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FacturasCompra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProveedorNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProveedorIdentificacion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Tratamiento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MotivoFiscal = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CreditoFiscalConfirmado = table.Column<bool>(type: "bit", nullable: false),
                    Neto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Iva = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NetoGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IvaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuentaProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaIvaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturasCompra", x => x.Id);
                    table.UniqueConstraint("AK_FacturasCompra_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_FacturasCompra_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacturasCompra_CuentasContables_CuentaIvaId",
                        column: x => x.CuentaIvaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacturasCompra_CuentasContables_CuentaProveedorId",
                        column: x => x.CuentaProveedorId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FacturasCompra_Proveedores_EmpresaId_ProveedorId",
                        columns: x => new { x.EmpresaId, x.ProveedorId },
                        principalTable: "Proveedores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LineasFacturaCompra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovimientoNumero = table.Column<long>(type: "bigint", nullable: false),
                    Articulo = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Neto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImportePendienteGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasFacturaCompra", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasFacturaCompra_FacturasCompra_EmpresaId_FacturaId",
                        columns: x => new { x.EmpresaId, x.FacturaId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LineasFacturaCompra_MovimientosInventario_MovimientoId",
                        column: x => x.MovimientoId,
                        principalTable: "MovimientosInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_AsientoId",
                table: "FacturasCompra",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_CuentaIvaId",
                table: "FacturasCompra",
                column: "CuentaIvaId");

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_CuentaProveedorId",
                table: "FacturasCompra",
                column: "CuentaProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_EmpresaId_ProveedorId_Referencia",
                table: "FacturasCompra",
                columns: new[] { "EmpresaId", "ProveedorId", "Referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_EmpresaId_SolicitudId",
                table: "FacturasCompra",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LineasFacturaCompra_EmpresaId_FacturaId",
                table: "LineasFacturaCompra",
                columns: new[] { "EmpresaId", "FacturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_LineasFacturaCompra_MovimientoId",
                table: "LineasFacturaCompra",
                column: "MovimientoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM FacturasCompra) THROW 51006, 'Existen facturas; no se permite borrar su auditoria', 1;");
            migrationBuilder.DropTable(
                name: "LineasFacturaCompra");

            migrationBuilder.DropTable(
                name: "FacturasCompra");
        }
    }
}
