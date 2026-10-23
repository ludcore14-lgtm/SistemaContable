using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddConciliacionesBancarias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_CuentasContables_EmpresaId_Id",
                table: "CuentasContables",
                columns: new[] { "EmpresaId", "Id" });

            migrationBuilder.CreateTable(
                name: "CuentasBancarias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaContableId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Banco = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Alias = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentasBancarias", x => x.Id);
                    table.UniqueConstraint("AK_CuentasBancarias_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_CuentaBancaria_Moneda", "[Moneda] = 'GTQ'");
                    table.ForeignKey(
                        name: "FK_CuentasBancarias_CuentasContables_EmpresaId_CuentaContableId",
                        columns: x => new { x.EmpresaId, x.CuentaContableId },
                        principalTable: "CuentasContables",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ConciliacionesBancarias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaBancariaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Desde = table.Column<DateOnly>(type: "date", nullable: false),
                    Hasta = table.Column<DateOnly>(type: "date", nullable: false),
                    SaldoInicial = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoFinal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Cerrada = table.Column<bool>(type: "bit", nullable: false),
                    Descartada = table.Column<bool>(type: "bit", nullable: false),
                    DocumentoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HuellaLibroCierre = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReporteCierreJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConciliacionesBancarias", x => x.Id);
                    table.UniqueConstraint("AK_ConciliacionesBancarias_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_Conciliacion_Documento", "ISJSON([DocumentoJson]) = 1");
                    table.CheckConstraint("CK_Conciliacion_Fechas", "[Desde] <= [Hasta] AND [Version] > 0");
                    table.ForeignKey(
                        name: "FK_ConciliacionesBancarias_CuentasBancarias_EmpresaId_CuentaBancariaId",
                        columns: x => new { x.EmpresaId, x.CuentaBancariaId },
                        principalTable: "CuentasBancarias",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventosConciliacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConciliacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    DocumentoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosConciliacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EventosConciliacion_ConciliacionesBancarias_EmpresaId_ConciliacionId",
                        columns: x => new { x.EmpresaId, x.ConciliacionId },
                        principalTable: "ConciliacionesBancarias",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservasConciliacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConciliacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DetalleAsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReservasConciliacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReservasConciliacion_ConciliacionesBancarias_EmpresaId_ConciliacionId",
                        columns: x => new { x.EmpresaId, x.ConciliacionId },
                        principalTable: "ConciliacionesBancarias",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReservasConciliacion_DetallesAsiento_DetalleAsientoId",
                        column: x => x.DetalleAsientoId,
                        principalTable: "DetallesAsiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConciliacionesBancarias_CuentaBancariaId",
                table: "ConciliacionesBancarias",
                column: "CuentaBancariaId",
                unique: true,
                filter: "[Cerrada] = 0 AND [Descartada] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ConciliacionesBancarias_CuentaBancariaId_Desde_Hasta",
                table: "ConciliacionesBancarias",
                columns: new[] { "CuentaBancariaId", "Desde", "Hasta" },
                unique: true,
                filter: "[Descartada] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ConciliacionesBancarias_EmpresaId_CuentaBancariaId",
                table: "ConciliacionesBancarias",
                columns: new[] { "EmpresaId", "CuentaBancariaId" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentasBancarias_EmpresaId_CuentaContableId",
                table: "CuentasBancarias",
                columns: new[] { "EmpresaId", "CuentaContableId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentasBancarias_EmpresaId_SolicitudId",
                table: "CuentasBancarias",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventosConciliacion_ConciliacionId_Version",
                table: "EventosConciliacion",
                columns: new[] { "ConciliacionId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventosConciliacion_EmpresaId_ConciliacionId",
                table: "EventosConciliacion",
                columns: new[] { "EmpresaId", "ConciliacionId" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosConciliacion_EmpresaId_SolicitudId",
                table: "EventosConciliacion",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservasConciliacion_DetalleAsientoId",
                table: "ReservasConciliacion",
                column: "DetalleAsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReservasConciliacion_EmpresaId_ConciliacionId",
                table: "ReservasConciliacion",
                columns: new[] { "EmpresaId", "ConciliacionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosConciliacion");

            migrationBuilder.DropTable(
                name: "ReservasConciliacion");

            migrationBuilder.DropTable(
                name: "ConciliacionesBancarias");

            migrationBuilder.DropTable(
                name: "CuentasBancarias");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CuentasContables_EmpresaId_Id",
                table: "CuentasContables");
        }
    }
}
