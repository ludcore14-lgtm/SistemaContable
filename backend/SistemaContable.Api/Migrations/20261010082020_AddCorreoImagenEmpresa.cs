using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCorreoImagenEmpresa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CorreosProgramados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Destinatario = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Asunto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AdjuntoProtegido = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NombreAdjunto = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EnviarUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Error = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TipoOrigen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VersionOrigen = table.Column<int>(type: "int", nullable: true),
                    EnviadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorreosProgramados", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CuentasCorreo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Proveedor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Servidor = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Puerto = table.Column<int>(type: "int", nullable: false),
                    Seguridad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Login = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Secreto = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClientId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DeviceCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DeviceExpira = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentasCorreo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImagenesEmpresa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DataUrl = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImagenesEmpresa", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CorreosProgramados_Estado_EnviarUtc",
                table: "CorreosProgramados",
                columns: new[] { "Estado", "EnviarUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentasCorreo_EmpresaId_UsuarioId",
                table: "CuentasCorreo",
                columns: new[] { "EmpresaId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImagenesEmpresa_EmpresaId",
                table: "ImagenesEmpresa",
                column: "EmpresaId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CorreosProgramados");

            migrationBuilder.DropTable(
                name: "CuentasCorreo");

            migrationBuilder.DropTable(
                name: "ImagenesEmpresa");
        }
    }
}
