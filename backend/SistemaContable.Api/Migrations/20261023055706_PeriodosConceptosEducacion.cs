using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class PeriodosConceptosEducacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_Mes",
                table: "EduCargos");

            migrationBuilder.AddColumn<Guid>(
                name: "PeriodoId",
                table: "EduEstudiantes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Concepto",
                table: "EduCargos",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Mensualidad");

            migrationBuilder.AddColumn<Guid>(
                name: "PeriodoId",
                table: "EduCargos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PeriodoNombre",
                table: "EduCargos",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "Vencimiento",
                table: "EduCargos",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EduPeriodos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CarreraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    Fin = table.Column<DateOnly>(type: "date", nullable: false),
                    Mensualidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Inscripcion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Graduacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cursos = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduPeriodos", x => x.Id);
                    table.UniqueConstraint("AK_EduPeriodos_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_EduPeriodos_EduCarreras_EmpresaId_CarreraId",
                        columns: x => new { x.EmpresaId, x.CarreraId },
                        principalTable: "EduCarreras",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EduEstudiantes_EmpresaId_PeriodoId",
                table: "EduEstudiantes",
                columns: new[] { "EmpresaId", "PeriodoId" });

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_Mes_PeriodoId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "EstudianteId", "Mes", "PeriodoId" },
                unique: true,
                filter: "[Anulado] = 0 AND [Concepto] = 'Mensualidad'");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_PeriodoId_Concepto",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "EstudianteId", "PeriodoId", "Concepto" },
                unique: true,
                filter: "[Anulado] = 0 AND [Concepto] <> 'Mensualidad'");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_PeriodoId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "PeriodoId" });

            migrationBuilder.CreateIndex(
                name: "IX_EduPeriodos_EmpresaId_CarreraId_Nombre",
                table: "EduPeriodos",
                columns: new[] { "EmpresaId", "CarreraId", "Nombre" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EduCargos_EduPeriodos_EmpresaId_PeriodoId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "PeriodoId" },
                principalTable: "EduPeriodos",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EduEstudiantes_EduPeriodos_EmpresaId_PeriodoId",
                table: "EduEstudiantes",
                columns: new[] { "EmpresaId", "PeriodoId" },
                principalTable: "EduPeriodos",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EduCargos_EduPeriodos_EmpresaId_PeriodoId",
                table: "EduCargos");

            migrationBuilder.DropForeignKey(
                name: "FK_EduEstudiantes_EduPeriodos_EmpresaId_PeriodoId",
                table: "EduEstudiantes");

            migrationBuilder.DropTable(
                name: "EduPeriodos");

            migrationBuilder.DropIndex(
                name: "IX_EduEstudiantes_EmpresaId_PeriodoId",
                table: "EduEstudiantes");

            migrationBuilder.DropIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_Mes_PeriodoId",
                table: "EduCargos");

            migrationBuilder.DropIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_PeriodoId_Concepto",
                table: "EduCargos");

            migrationBuilder.DropIndex(
                name: "IX_EduCargos_EmpresaId_PeriodoId",
                table: "EduCargos");

            migrationBuilder.DropColumn(
                name: "PeriodoId",
                table: "EduEstudiantes");

            migrationBuilder.DropColumn(
                name: "Concepto",
                table: "EduCargos");

            migrationBuilder.DropColumn(
                name: "PeriodoId",
                table: "EduCargos");

            migrationBuilder.DropColumn(
                name: "PeriodoNombre",
                table: "EduCargos");

            migrationBuilder.DropColumn(
                name: "Vencimiento",
                table: "EduCargos");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_Mes",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "EstudianteId", "Mes" },
                unique: true,
                filter: "[Anulado] = 0");
        }
    }
}
