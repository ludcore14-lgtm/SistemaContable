using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPagosProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PagosProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaSalidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaDiferenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    SalidaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeudaCanceladaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiferenciaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosProveedor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagosProveedor_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosProveedor_CuentasContables_CuentaDiferenciaId",
                        column: x => x.CuentaDiferenciaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosProveedor_CuentasContables_CuentaSalidaId",
                        column: x => x.CuentaSalidaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagosProveedor_FacturasCompra_EmpresaId_FacturaId",
                        columns: x => new { x.EmpresaId, x.FacturaId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_AsientoId",
                table: "PagosProveedor",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_CuentaDiferenciaId",
                table: "PagosProveedor",
                column: "CuentaDiferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_CuentaSalidaId",
                table: "PagosProveedor",
                column: "CuentaSalidaId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_EmpresaId_CuentaSalidaId_Referencia",
                table: "PagosProveedor",
                columns: new[] { "EmpresaId", "CuentaSalidaId", "Referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_EmpresaId_FacturaId",
                table: "PagosProveedor",
                columns: new[] { "EmpresaId", "FacturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_PagosProveedor_EmpresaId_SolicitudId",
                table: "PagosProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM PagosProveedor) THROW 51010, 'Hay pagos registrados. No se puede eliminar su auditoría.', 1;");
            migrationBuilder.DropTable(
                name: "PagosProveedor");
        }
    }
}
