using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class CarrerasTarifasLotesEducacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CarreraId",
                table: "EduEstudiantes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CarreraId",
                table: "EduCargos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EduCarreras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Mensualidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduCarreras", x => x.Id);
                    table.UniqueConstraint("AK_EduCarreras_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_EduCarreras_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EduLotes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduLotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EduLotes_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EduEstudiantes_EmpresaId_CarreraId",
                table: "EduEstudiantes",
                columns: new[] { "EmpresaId", "CarreraId" });

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_CarreraId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "CarreraId" });

            migrationBuilder.CreateIndex(
                name: "IX_EduCarreras_EmpresaId_Codigo",
                table: "EduCarreras",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduLotes_EmpresaId_SolicitudId",
                table: "EduLotes",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EduCargos_EduCarreras_EmpresaId_CarreraId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "CarreraId" },
                principalTable: "EduCarreras",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EduEstudiantes_EduCarreras_EmpresaId_CarreraId",
                table: "EduEstudiantes",
                columns: new[] { "EmpresaId", "CarreraId" },
                principalTable: "EduCarreras",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EduCargos_EduCarreras_EmpresaId_CarreraId",
                table: "EduCargos");

            migrationBuilder.DropForeignKey(
                name: "FK_EduEstudiantes_EduCarreras_EmpresaId_CarreraId",
                table: "EduEstudiantes");

            migrationBuilder.DropTable(
                name: "EduCarreras");

            migrationBuilder.DropTable(
                name: "EduLotes");

            migrationBuilder.DropIndex(
                name: "IX_EduEstudiantes_EmpresaId_CarreraId",
                table: "EduEstudiantes");

            migrationBuilder.DropIndex(
                name: "IX_EduCargos_EmpresaId_CarreraId",
                table: "EduCargos");

            migrationBuilder.DropColumn(
                name: "CarreraId",
                table: "EduEstudiantes");

            migrationBuilder.DropColumn(
                name: "CarreraId",
                table: "EduCargos");
        }
    }
}
