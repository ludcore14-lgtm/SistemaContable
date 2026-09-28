using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddReversionesPagoProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_PagosProveedor_EmpresaId_Id",
                table: "PagosProveedor",
                columns: new[] { "EmpresaId", "Id" });

            migrationBuilder.CreateTable(
                name: "ReversionesPagoProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PagoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReversionesPagoProveedor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReversionesPagoProveedor_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReversionesPagoProveedor_PagosProveedor_EmpresaId_PagoId",
                        columns: x => new { x.EmpresaId, x.PagoId },
                        principalTable: "PagosProveedor",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesPagoProveedor_AsientoId",
                table: "ReversionesPagoProveedor",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesPagoProveedor_EmpresaId_PagoId",
                table: "ReversionesPagoProveedor",
                columns: new[] { "EmpresaId", "PagoId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesPagoProveedor_EmpresaId_SolicitudId",
                table: "ReversionesPagoProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesPagoProveedor_PagoId",
                table: "ReversionesPagoProveedor",
                column: "PagoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM ReversionesPagoProveedor) THROW 51012, 'Hay reversiones registradas. No se puede eliminar su auditoría.', 1;");
            migrationBuilder.DropTable(
                name: "ReversionesPagoProveedor");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_PagosProveedor_EmpresaId_Id",
                table: "PagosProveedor");
        }
    }
}
