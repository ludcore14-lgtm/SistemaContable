using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFichaMedicaDiagnostico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Diagnostico",
                table: "ConsultasAgenda",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "FichasMedicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PacienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    EstadoAlergias = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Alergias = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AntecedentesPersonales = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    AntecedentesFamiliares = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    MedicamentosActuales = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Profesional = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FichasMedicas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FichasMedicas_PacientesConsulta_PacienteId",
                        column: x => x.PacienteId,
                        principalTable: "PacientesConsulta",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_FichasMedicas_EmpresaId_PacienteId_Version",
                table: "FichasMedicas",
                columns: new[] { "EmpresaId", "PacienteId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FichasMedicas_PacienteId",
                table: "FichasMedicas",
                column: "PacienteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FichasMedicas");

            migrationBuilder.DropColumn(
                name: "Diagnostico",
                table: "ConsultasAgenda");
        }
    }
}
