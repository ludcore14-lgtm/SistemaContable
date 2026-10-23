using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class EducacionColegiaturasAvisosDiarios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EduConfiguraciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaCobrarId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuentaIngresoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuentaIngresoMoraId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RecordatoriosActivos = table.Column<bool>(type: "bit", nullable: false),
                    UsuarioCorreoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    HoraRecordatorio = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduConfiguraciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EduConfiguraciones_CuentasContables_CuentaCobrarId",
                        column: x => x.CuentaCobrarId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduConfiguraciones_CuentasContables_CuentaIngresoId",
                        column: x => x.CuentaIngresoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduConfiguraciones_CuentasContables_CuentaIngresoMoraId",
                        column: x => x.CuentaIngresoMoraId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduConfiguraciones_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduConfiguraciones_Usuarios_UsuarioCorreoId",
                        column: x => x.UsuarioCorreoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EduEstudiantes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Programa = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    RecibirRecordatorios = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduEstudiantes", x => x.Id);
                    table.UniqueConstraint("AK_EduEstudiantes_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_EduEstudiantes_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EduAvisos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstudianteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    CorreoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduAvisos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EduAvisos_CorreosProgramados_CorreoId",
                        column: x => x.CorreoId,
                        principalTable: "CorreosProgramados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduAvisos_EduEstudiantes_EmpresaId_EstudianteId",
                        columns: x => new { x.EmpresaId, x.EstudianteId },
                        principalTable: "EduEstudiantes",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EduCargos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstudianteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Mes = table.Column<DateOnly>(type: "date", nullable: false),
                    Mensualidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaCobrarId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaIngresoMoraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AnuladoPor = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduCargos", x => x.Id);
                    table.UniqueConstraint("AK_EduCargos_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_EduCargos_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduCargos_CuentasContables_CuentaCobrarId",
                        column: x => x.CuentaCobrarId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduCargos_CuentasContables_CuentaIngresoMoraId",
                        column: x => x.CuentaIngresoMoraId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduCargos_EduEstudiantes_EmpresaId_EstudianteId",
                        columns: x => new { x.EmpresaId, x.EstudianteId },
                        principalTable: "EduEstudiantes",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EduPagos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CargoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Huella = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Mensualidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Mora = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoMensualidadDespues = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoMoraDespues = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuentaCajaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AnuladoPor = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EduPagos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EduPagos_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduPagos_CuentasContables_CuentaCajaId",
                        column: x => x.CuentaCajaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EduPagos_EduCargos_EmpresaId_CargoId",
                        columns: x => new { x.EmpresaId, x.CargoId },
                        principalTable: "EduCargos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EduAvisos_CorreoId",
                table: "EduAvisos",
                column: "CorreoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduAvisos_EmpresaId_EstudianteId_Fecha",
                table: "EduAvisos",
                columns: new[] { "EmpresaId", "EstudianteId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_AsientoId",
                table: "EduCargos",
                column: "AsientoId");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_CuentaCobrarId",
                table: "EduCargos",
                column: "CuentaCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_CuentaIngresoMoraId",
                table: "EduCargos",
                column: "CuentaIngresoMoraId");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_EstudianteId_Mes",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "EstudianteId", "Mes" },
                unique: true,
                filter: "[Anulado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_EduCargos_EmpresaId_SolicitudId",
                table: "EduCargos",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduConfiguraciones_CuentaCobrarId",
                table: "EduConfiguraciones",
                column: "CuentaCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_EduConfiguraciones_CuentaIngresoId",
                table: "EduConfiguraciones",
                column: "CuentaIngresoId");

            migrationBuilder.CreateIndex(
                name: "IX_EduConfiguraciones_CuentaIngresoMoraId",
                table: "EduConfiguraciones",
                column: "CuentaIngresoMoraId");

            migrationBuilder.CreateIndex(
                name: "IX_EduConfiguraciones_EmpresaId",
                table: "EduConfiguraciones",
                column: "EmpresaId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduConfiguraciones_UsuarioCorreoId",
                table: "EduConfiguraciones",
                column: "UsuarioCorreoId");

            migrationBuilder.CreateIndex(
                name: "IX_EduEstudiantes_EmpresaId_Codigo",
                table: "EduEstudiantes",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduPagos_AsientoId",
                table: "EduPagos",
                column: "AsientoId");

            migrationBuilder.CreateIndex(
                name: "IX_EduPagos_CuentaCajaId",
                table: "EduPagos",
                column: "CuentaCajaId");

            migrationBuilder.CreateIndex(
                name: "IX_EduPagos_EmpresaId_CargoId",
                table: "EduPagos",
                columns: new[] { "EmpresaId", "CargoId" });

            migrationBuilder.CreateIndex(
                name: "IX_EduPagos_EmpresaId_Numero",
                table: "EduPagos",
                columns: new[] { "EmpresaId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EduPagos_EmpresaId_SolicitudId",
                table: "EduPagos",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EduAvisos");

            migrationBuilder.DropTable(
                name: "EduConfiguraciones");

            migrationBuilder.DropTable(
                name: "EduPagos");

            migrationBuilder.DropTable(
                name: "EduCargos");

            migrationBuilder.DropTable(
                name: "EduEstudiantes");
        }
    }
}
