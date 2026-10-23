using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddConfiguracionVentaContable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionesVentaContable",
                columns: table => new
                {
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaClienteGTQ = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaClienteUSD = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuentaIngreso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaIva = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CajaGTQ = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CajaUSD = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ActualizadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesVentaContable", x => x.EmpresaId);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesVentaContable");
        }
    }
}
