using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRhPortalCalendario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AprobadorJefeId",
                table: "RhSolicitudes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaJefeUtc",
                table: "RhSolicitudes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaRhUtc",
                table: "RhSolicitudes",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "JefeUsuarioId",
                table: "RhSolicitudes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolucionJefe",
                table: "RhSolicitudes",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "JefeUsuarioId",
                table: "RhDepartamentos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RhConfiguracionesEmpleados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpleadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DiasSemana = table.Column<int>(type: "int", nullable: false),
                    HorasDiarias = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Entrada = table.Column<TimeOnly>(type: "time", nullable: false),
                    DescansoMinutos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    JornadaAutomaticaDesde = table.Column<DateOnly>(type: "date", nullable: true),
                    VacacionesAutomaticasDesde = table.Column<DateOnly>(type: "date", nullable: true),
                    VacacionesAnuales = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RhConfiguracionesEmpleados", x => x.Id);
                    table.UniqueConstraint("AK_RhConfiguracionesEmpleados_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_RhConfiguracionesEmpleados_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RhConfiguracionesEmpleados_RhEmpleados_EmpresaId_EmpleadoId",
                        columns: x => new { x.EmpresaId, x.EmpleadoId },
                        principalTable: "RhEmpleados",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RhConfiguracionesEmpleados_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RhFeriados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Fraccion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RhFeriados", x => x.Id);
                    table.UniqueConstraint("AK_RhFeriados_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_RhFeriados_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RhHorasExtras",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpleadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Horas = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SolicitanteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JefeUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AprobadorJefeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FechaJefeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ResolucionJefe = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ResolutorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FechaRhUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Resolucion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RhHorasExtras", x => x.Id);
                    table.UniqueConstraint("AK_RhHorasExtras_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_RhHorasExtras_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RhHorasExtras_RhEmpleados_EmpresaId_EmpleadoId",
                        columns: x => new { x.EmpresaId, x.EmpleadoId },
                        principalTable: "RhEmpleados",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RhDepartamentos_JefeUsuarioId",
                table: "RhDepartamentos",
                column: "JefeUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RhConfiguracionesEmpleados_EmpresaId_EmpleadoId",
                table: "RhConfiguracionesEmpleados",
                columns: new[] { "EmpresaId", "EmpleadoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RhConfiguracionesEmpleados_EmpresaId_UsuarioId",
                table: "RhConfiguracionesEmpleados",
                columns: new[] { "EmpresaId", "UsuarioId" },
                unique: true,
                filter: "[UsuarioId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RhConfiguracionesEmpleados_UsuarioId",
                table: "RhConfiguracionesEmpleados",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RhFeriados_EmpresaId_Fecha",
                table: "RhFeriados",
                columns: new[] { "EmpresaId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RhHorasExtras_EmpresaId_EmpleadoId_Fecha",
                table: "RhHorasExtras",
                columns: new[] { "EmpresaId", "EmpleadoId", "Fecha" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RhDepartamentos_Usuarios_JefeUsuarioId",
                table: "RhDepartamentos",
                column: "JefeUsuarioId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RhDepartamentos_Usuarios_JefeUsuarioId",
                table: "RhDepartamentos");

            migrationBuilder.DropTable(
                name: "RhConfiguracionesEmpleados");

            migrationBuilder.DropTable(
                name: "RhFeriados");

            migrationBuilder.DropTable(
                name: "RhHorasExtras");

            migrationBuilder.DropIndex(
                name: "IX_RhDepartamentos_JefeUsuarioId",
                table: "RhDepartamentos");

            migrationBuilder.DropColumn(
                name: "AprobadorJefeId",
                table: "RhSolicitudes");

            migrationBuilder.DropColumn(
                name: "FechaJefeUtc",
                table: "RhSolicitudes");

            migrationBuilder.DropColumn(
                name: "FechaRhUtc",
                table: "RhSolicitudes");

            migrationBuilder.DropColumn(
                name: "JefeUsuarioId",
                table: "RhSolicitudes");

            migrationBuilder.DropColumn(
                name: "ResolucionJefe",
                table: "RhSolicitudes");

            migrationBuilder.DropColumn(
                name: "JefeUsuarioId",
                table: "RhDepartamentos");
        }
    }
}
