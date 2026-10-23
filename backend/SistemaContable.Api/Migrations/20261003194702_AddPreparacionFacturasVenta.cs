using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPreparacionFacturasVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RegimenIva",
                table: "Empresas",
                type: "nvarchar(25)",
                maxLength: 25,
                nullable: false,
                defaultValue: "SinConfigurar");

            migrationBuilder.CreateTable(
                name: "PreparacionesFacturaVenta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntregaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EntregaNumero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OrdenNumero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Vencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    DatosJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AuditoriaJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreparacionesFacturaVenta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreparacionesFacturaVenta_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PreparacionesFacturaVenta_EntregasVenta_EmpresaId_EntregaId",
                        columns: x => new { x.EmpresaId, x.EntregaId },
                        principalTable: "EntregasVenta",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_EntregaId",
                table: "PreparacionesFacturaVenta",
                columns: new[] { "EmpresaId", "EntregaId" },
                unique: true,
                filter: "[Estado] <> 'Anulada'");

            migrationBuilder.CreateIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_Numero",
                table: "PreparacionesFacturaVenta",
                columns: new[] { "EmpresaId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PreparacionesFacturaVenta_EmpresaId_SolicitudId",
                table: "PreparacionesFacturaVenta",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PreparacionesFacturaVenta");

            migrationBuilder.DropColumn(
                name: "RegimenIva",
                table: "Empresas");
        }
    }
}
