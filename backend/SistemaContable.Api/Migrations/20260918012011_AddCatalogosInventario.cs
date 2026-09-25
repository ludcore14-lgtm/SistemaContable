using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CatalogosInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    UnidadMedidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogosInventario", x => x.Id);
                    table.UniqueConstraint("AK_CatalogosInventario_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_CatalogosInventario_Tipo", "[Tipo] IN ('unidades', 'bodegas', 'productos')");
                    table.CheckConstraint("CK_CatalogosInventario_Unidad", "([Tipo] = 'productos' AND [UnidadMedidaId] IS NOT NULL) OR ([Tipo] <> 'productos' AND [UnidadMedidaId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_CatalogosInventario_CatalogosInventario_EmpresaId_UnidadMedidaId",
                        columns: x => new { x.EmpresaId, x.UnidadMedidaId },
                        principalTable: "CatalogosInventario",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CatalogosInventario_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogosInventario_EmpresaId_Tipo_Codigo",
                table: "CatalogosInventario",
                columns: new[] { "EmpresaId", "Tipo", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogosInventario_EmpresaId_UnidadMedidaId",
                table: "CatalogosInventario",
                columns: new[] { "EmpresaId", "UnidadMedidaId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogosInventario");
        }
    }
}
