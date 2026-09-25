using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class ProveedoresUnicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdentificacionUnica",
                table: "Proveedores",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true,
                computedColumnSql: "NULLIF(UPPER(REPLACE(REPLACE(REPLACE([Identificacion], '-', ''), ' ', ''), CHAR(9), '')), '') COLLATE Latin1_General_100_CI_AS",
                stored: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreUnico",
                table: "Proveedores",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                computedColumnSql: "REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(UPPER(LTRIM(RTRIM([Nombre]))), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' '), '  ', ' ') COLLATE Latin1_General_100_CI_AS",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_EmpresaId_IdentificacionUnica",
                table: "Proveedores",
                columns: new[] { "EmpresaId", "IdentificacionUnica" },
                unique: true,
                filter: "[Identificacion] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedores_EmpresaId_NombreUnico",
                table: "Proveedores",
                columns: new[] { "EmpresaId", "NombreUnico" },
                unique: true,
                filter: "[Nombre] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proveedores_EmpresaId_IdentificacionUnica",
                table: "Proveedores");

            migrationBuilder.DropIndex(
                name: "IX_Proveedores_EmpresaId_NombreUnico",
                table: "Proveedores");

            migrationBuilder.DropColumn(
                name: "IdentificacionUnica",
                table: "Proveedores");

            migrationBuilder.DropColumn(
                name: "NombreUnico",
                table: "Proveedores");
        }
    }
}

