using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class CitasTratamientosReunion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ConsultaOrigenId",
                table: "FichasMedicas",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReprogramacionesCita",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CitaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaAnterior = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraAnterior = table.Column<TimeOnly>(type: "time", nullable: false),
                    FinAnterior = table.Column<TimeOnly>(type: "time", nullable: false),
                    ProfesionalAnterior = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    FechaNueva = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraNueva = table.Column<TimeOnly>(type: "time", nullable: false),
                    FinNueva = table.Column<TimeOnly>(type: "time", nullable: false),
                    ProfesionalNuevo = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    VersionCita = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReprogramacionesCita", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReprogramacionesCita_EventosAgenda_CitaId",
                        column: x => x.CitaId,
                        principalTable: "EventosAgenda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FichasMedicas_ConsultaOrigenId",
                table: "FichasMedicas",
                column: "ConsultaOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_FichasMedicas_EmpresaId_ConsultaOrigenId",
                table: "FichasMedicas",
                columns: new[] { "EmpresaId", "ConsultaOrigenId" },
                unique: true,
                filter: "[ConsultaOrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReprogramacionesCita_CitaId",
                table: "ReprogramacionesCita",
                column: "CitaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReprogramacionesCita_EmpresaId_CitaId_VersionCita",
                table: "ReprogramacionesCita",
                columns: new[] { "EmpresaId", "CitaId", "VersionCita" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_FichasMedicas_ConsultasAgenda_ConsultaOrigenId",
                table: "FichasMedicas",
                column: "ConsultaOrigenId",
                principalTable: "ConsultasAgenda",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FichasMedicas_ConsultasAgenda_ConsultaOrigenId",
                table: "FichasMedicas");

            migrationBuilder.DropTable(
                name: "ReprogramacionesCita");

            migrationBuilder.DropIndex(
                name: "IX_FichasMedicas_ConsultaOrigenId",
                table: "FichasMedicas");

            migrationBuilder.DropIndex(
                name: "IX_FichasMedicas_EmpresaId_ConsultaOrigenId",
                table: "FichasMedicas");

            migrationBuilder.DropColumn(
                name: "ConsultaOrigenId",
                table: "FichasMedicas");
        }
    }
}
