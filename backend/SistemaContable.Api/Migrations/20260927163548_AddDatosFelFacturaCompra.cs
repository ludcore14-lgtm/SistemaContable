using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDatosFelFacturaCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AutorizacionFel",
                table: "FacturasCompra",
                type: "nvarchar(36)",
                maxLength: 36,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsFel",
                table: "FacturasCompra",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "NumeroFel",
                table: "FacturasCompra",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerieFel",
                table: "FacturasCompra",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoDte",
                table: "FacturasCompra",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_EmpresaId_AutorizacionFel",
                table: "FacturasCompra",
                columns: new[] { "EmpresaId", "AutorizacionFel" },
                unique: true,
                filter: "[AutorizacionFel] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FacturasCompra_EmpresaId_ProveedorId_SerieFel_NumeroFel",
                table: "FacturasCompra",
                columns: new[] { "EmpresaId", "ProveedorId", "SerieFel", "NumeroFel" },
                unique: true,
                filter: "[SerieFel] IS NOT NULL AND [NumeroFel] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM FacturasCompra WHERE EsFel=1) THROW 51009, 'Existen datos FEL registrados. No se puede eliminar su auditoría.', 1;");
            migrationBuilder.DropIndex(
                name: "IX_FacturasCompra_EmpresaId_AutorizacionFel",
                table: "FacturasCompra");

            migrationBuilder.DropIndex(
                name: "IX_FacturasCompra_EmpresaId_ProveedorId_SerieFel_NumeroFel",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "AutorizacionFel",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "EsFel",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "NumeroFel",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "SerieFel",
                table: "FacturasCompra");

            migrationBuilder.DropColumn(
                name: "TipoDte",
                table: "FacturasCompra");
        }
    }
}
