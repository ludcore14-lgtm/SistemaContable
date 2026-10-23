using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class FirmaCorreoCuenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FirmaImagenBase64",
                table: "CuentasCorreo",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaImagenTipo",
                table: "CuentasCorreo",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmaTexto",
                table: "CuentasCorreo",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FirmaImagenBase64",
                table: "CuentasCorreo");

            migrationBuilder.DropColumn(
                name: "FirmaImagenTipo",
                table: "CuentasCorreo");

            migrationBuilder.DropColumn(
                name: "FirmaTexto",
                table: "CuentasCorreo");
        }
    }
}
