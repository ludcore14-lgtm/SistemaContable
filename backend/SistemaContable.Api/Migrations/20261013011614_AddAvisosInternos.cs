using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAvisosInternos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AvisosInternos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmisorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(max)", maxLength: 20000, nullable: false),
                    TipoOrigen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionOrigen = table.Column<int>(type: "int", nullable: true),
                    EnviarUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LeidoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AvisosInternos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AvisosInternos_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AvisosInternos_Usuarios_EmisorId",
                        column: x => x.EmisorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AvisosInternos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AvisosInternos_EmisorId",
                table: "AvisosInternos",
                column: "EmisorId");

            migrationBuilder.CreateIndex(
                name: "IX_AvisosInternos_EmpresaId_EmisorId_SolicitudId_UsuarioId",
                table: "AvisosInternos",
                columns: new[] { "EmpresaId", "EmisorId", "SolicitudId", "UsuarioId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AvisosInternos_EmpresaId_UsuarioId_EnviarUtc",
                table: "AvisosInternos",
                columns: new[] { "EmpresaId", "UsuarioId", "EnviarUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AvisosInternos_UsuarioId",
                table: "AvisosInternos",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AvisosInternos");
        }
    }
}
