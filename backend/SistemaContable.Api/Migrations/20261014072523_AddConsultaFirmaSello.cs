using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddConsultaFirmaSello : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FirmaImagen",
                table: "ConsultasAgenda",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmanteColegiado",
                table: "ConsultasAgenda",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FirmanteNombre",
                table: "ConsultasAgenda",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelloImagen",
                table: "ConsultasAgenda",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FirmaImagen",
                table: "ConsultasAgenda");

            migrationBuilder.DropColumn(
                name: "FirmanteColegiado",
                table: "ConsultasAgenda");

            migrationBuilder.DropColumn(
                name: "FirmanteNombre",
                table: "ConsultasAgenda");

            migrationBuilder.DropColumn(
                name: "SelloImagen",
                table: "ConsultasAgenda");
        }
    }
}
