using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentidadClientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NumeroIdentificacion",
                table: "Clientes",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimerApellido",
                table: "Clientes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrimerNombre",
                table: "Clientes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SegundoApellido",
                table: "Clientes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SegundoNombre",
                table: "Clientes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoCliente",
                table: "Clientes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SinClasificar");

            migrationBuilder.AddColumn<string>(
                name: "TipoIdentificacion",
                table: "Clientes",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_EmpresaId_TipoIdentificacion_NumeroIdentificacion",
                table: "Clientes",
                columns: new[] { "EmpresaId", "TipoIdentificacion", "NumeroIdentificacion" },
                unique: true,
                filter: "[NumeroIdentificacion] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Clientes_EmpresaId_TipoIdentificacion_NumeroIdentificacion",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "NumeroIdentificacion",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "PrimerApellido",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "PrimerNombre",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "SegundoApellido",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "SegundoNombre",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "TipoCliente",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "TipoIdentificacion",
                table: "Clientes");
        }
    }
}
