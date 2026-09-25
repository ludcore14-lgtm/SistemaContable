using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class SepararMaestrosInventario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bodegas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bodegas", x => x.Id);
                    table.UniqueConstraint("AK_Bodegas_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_Bodegas_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UnidadesMedida",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnidadesMedida", x => x.Id);
                    table.UniqueConstraint("AK_UnidadesMedida_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_UnidadesMedida_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Articulos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnidadMedidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaPredeterminadaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TipoProducto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Articulos", x => x.Id);
                    table.UniqueConstraint("AK_Articulos_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_Articulos_Bodegas_EmpresaId_BodegaPredeterminadaId",
                        columns: x => new { x.EmpresaId, x.BodegaPredeterminadaId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Articulos_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Articulos_UnidadesMedida_EmpresaId_UnidadMedidaId",
                        columns: x => new { x.EmpresaId, x.UnidadMedidaId },
                        principalTable: "UnidadesMedida",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ArticulosBodegas",
                columns: table => new
                {
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BodegaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArticulosBodegas", x => new { x.EmpresaId, x.ArticuloId, x.BodegaId });
                    table.ForeignKey(
                        name: "FK_ArticulosBodegas_Articulos_EmpresaId_ArticuloId",
                        columns: x => new { x.EmpresaId, x.ArticuloId },
                        principalTable: "Articulos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ArticulosBodegas_Bodegas_EmpresaId_BodegaId",
                        columns: x => new { x.EmpresaId, x.BodegaId },
                        principalTable: "Bodegas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_EmpresaId_BodegaPredeterminadaId",
                table: "Articulos",
                columns: new[] { "EmpresaId", "BodegaPredeterminadaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_EmpresaId_Codigo",
                table: "Articulos",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_EmpresaId_UnidadMedidaId",
                table: "Articulos",
                columns: new[] { "EmpresaId", "UnidadMedidaId" });

            migrationBuilder.CreateIndex(
                name: "IX_ArticulosBodegas_EmpresaId_BodegaId",
                table: "ArticulosBodegas",
                columns: new[] { "EmpresaId", "BodegaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bodegas_EmpresaId_Codigo",
                table: "Bodegas",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UnidadesMedida_EmpresaId_Codigo",
                table: "UnidadesMedida",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);
            // La migración completa es transaccional. Las FK validan empresa y unidad real.
            migrationBuilder.Sql("""
                INSERT INTO [UnidadesMedida] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc])
                SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [CatalogosInventario] WHERE [Tipo] = 'unidades';
                IF EXISTS (SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [CatalogosInventario] WHERE [Tipo] = 'unidades' EXCEPT SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [UnidadesMedida])
                    THROW 51000, N'No se pudieron conservar todos los datos de UnidadesMedida.', 1;
                INSERT INTO [Bodegas] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc])
                SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [CatalogosInventario] WHERE [Tipo] = 'bodegas';
                IF EXISTS (SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [CatalogosInventario] WHERE [Tipo] = 'bodegas' EXCEPT SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc] FROM [Bodegas])
                    THROW 51000, N'No se pudieron conservar todos los datos de Bodegas.', 1;
                INSERT INTO [Articulos] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [UnidadMedidaId])
                SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [UnidadMedidaId] FROM [CatalogosInventario] WHERE [Tipo] = 'productos';
                IF EXISTS (SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [UnidadMedidaId] FROM [CatalogosInventario] WHERE [Tipo] = 'productos' EXCEPT SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [UnidadMedidaId] FROM [Articulos])
                    THROW 51000, N'No se pudieron conservar todos los datos de Articulos.', 1;
                """);
            migrationBuilder.DropTable(name: "CatalogosInventario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // El esquema anterior no puede representar clasificación ni asignaciones.
            // Bloquea la reversión en lugar de descartar esa información silenciosamente.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Articulos] WHERE [TipoProducto] IS NOT NULL OR [BodegaPredeterminadaId] IS NOT NULL)
                   OR EXISTS (SELECT 1 FROM [ArticulosBodegas])
                    THROW 51001, N'No se puede revertir sin perder asignaciones. Respalda y planifica la reversión de datos.', 1;
                """);

            migrationBuilder.CreateTable(
                name: "CatalogosInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UnidadMedidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
            migrationBuilder.Sql("""
                INSERT INTO [CatalogosInventario] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [Tipo], [UnidadMedidaId]) SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], 'unidades', NULL FROM [UnidadesMedida];
                INSERT INTO [CatalogosInventario] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [Tipo], [UnidadMedidaId]) SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], 'bodegas', NULL FROM [Bodegas];
                INSERT INTO [CatalogosInventario] ([Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], [Tipo], [UnidadMedidaId]) SELECT [Id], [EmpresaId], [Codigo], [Nombre], [Activo], [CreatedAtUtc], [UpdatedAtUtc], 'productos', [UnidadMedidaId] FROM [Articulos];
                """);
            migrationBuilder.DropTable(
                name: "ArticulosBodegas");

            migrationBuilder.DropTable(
                name: "Articulos");

            migrationBuilder.DropTable(
                name: "Bodegas");

            migrationBuilder.DropTable(
                name: "UnidadesMedida");

        }
    }
}
