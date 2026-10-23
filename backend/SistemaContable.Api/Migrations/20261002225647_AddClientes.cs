using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    MonedaPreferida = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    DireccionEntrega = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    CondicionPago = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    DiasCredito = table.Column<int>(type: "int", nullable: false),
                    LimiteCredito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActualizadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdentificacionUnica = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true, computedColumnSql: "NULLIF(NULLIF(UPPER(REPLACE(REPLACE(REPLACE([Identificacion], '-', ''), ' ', ''), CHAR(9), '')), 'CF'), '') COLLATE Latin1_General_100_CI_AS", stored: true),
                    NombreUnico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true, computedColumnSql: "REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(UPPER(LTRIM(RTRIM([Nombre]))), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' ') COLLATE Latin1_General_100_CI_AS", stored: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                    table.UniqueConstraint("AK_Clientes_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_Clientes_Credito", "[CondicionPago] IN ('Contado','Credito') AND [DiasCredito] BETWEEN 0 AND 365 AND [LimiteCredito] >= 0 AND ([CondicionPago] = 'Credito' OR ([DiasCredito] = 0 AND [LimiteCredito] = 0))");
                    table.ForeignKey(
                        name: "FK_Clientes_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_EmpresaId_Codigo",
                table: "Clientes",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_EmpresaId_IdentificacionUnica",
                table: "Clientes",
                columns: new[] { "EmpresaId", "IdentificacionUnica" },
                unique: true,
                filter: "[Identificacion] IS NOT NULL AND [Identificacion] <> 'CF'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Clientes");
        }
    }
}
