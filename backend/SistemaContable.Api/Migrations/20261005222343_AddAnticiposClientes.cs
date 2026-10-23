using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAnticiposClientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AnticiposCliente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CuentaAnticipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaCajaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnticiposCliente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnticiposCliente_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsosAnticipoCliente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnticipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CobroId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsosAnticipoCliente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsosAnticipoCliente_AnticiposCliente_AnticipoId",
                        column: x => x.AnticipoId,
                        principalTable: "AnticiposCliente",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposCliente_ClienteId",
                table: "AnticiposCliente",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposCliente_EmpresaId_SolicitudId",
                table: "AnticiposCliente",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsosAnticipoCliente_AnticipoId",
                table: "UsosAnticipoCliente",
                column: "AnticipoId");

            migrationBuilder.CreateIndex(
                name: "IX_UsosAnticipoCliente_EmpresaId_SolicitudId",
                table: "UsosAnticipoCliente",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsosAnticipoCliente");

            migrationBuilder.DropTable(
                name: "AnticiposCliente");
        }
    }
}
