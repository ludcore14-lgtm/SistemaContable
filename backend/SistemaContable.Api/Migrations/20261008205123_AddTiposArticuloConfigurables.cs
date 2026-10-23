using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTiposArticuloConfigurables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TipoArticuloId",
                table: "Articulos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TiposArticulo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Comportamiento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Prefijo = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Digitos = table.Column<int>(type: "int", nullable: false),
                    NumeroInicial = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiposArticulo", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Articulos_TipoArticuloId",
                table: "Articulos",
                column: "TipoArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_TiposArticulo_EmpresaId_Codigo",
                table: "TiposArticulo",
                columns: new[] { "EmpresaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiposArticulo_EmpresaId_Prefijo",
                table: "TiposArticulo",
                columns: new[] { "EmpresaId", "Prefijo" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Articulos_TiposArticulo_TipoArticuloId",
                table: "Articulos",
                column: "TipoArticuloId",
                principalTable: "TiposArticulo",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("INSERT INTO TiposArticulo (Id,EmpresaId,Codigo,Nombre,Comportamiento,Prefijo,Digitos,NumeroInicial,Activo,Version,Usuario,CreatedAtUtc) SELECT NEWID(),e.Id,t.Codigo,t.Nombre,t.Codigo,t.Prefijo,6,1,1,NEWID(),N'Configuración inicial',SYSUTCDATETIME() FROM Empresas e CROSS JOIN (VALUES (N'Venta',N'Para venta',N'VEN-'),(N'Produccion',N'Insumo para producción',N'PRO-'),(N'ActivoFijo',N'Activo fijo',N'AF-'),(N'Servicio',N'Servicio',N'SRV-')) t(Codigo,Nombre,Prefijo); UPDATE a SET TipoArticuloId=t.Id FROM Articulos a JOIN TiposArticulo t ON a.EmpresaId=t.EmpresaId AND a.TipoProducto=t.Codigo;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS(SELECT 1 FROM TiposArticulo WHERE Codigo NOT IN ('Venta','Produccion','ActivoFijo','Servicio') OR Prefijo<>CASE Codigo WHEN 'Venta' THEN 'VEN-' WHEN 'Produccion' THEN 'PRO-' WHEN 'ActivoFijo' THEN 'AF-' ELSE 'SRV-' END OR Digitos<>6 OR NumeroInicial<>1 OR Activo=0) THROW 51009, 'No se puede borrar la configuracion personalizada de tipos de articulos.', 1;");
            migrationBuilder.DropForeignKey(
                name: "FK_Articulos_TiposArticulo_TipoArticuloId",
                table: "Articulos");

            migrationBuilder.DropTable(
                name: "TiposArticulo");

            migrationBuilder.DropIndex(
                name: "IX_Articulos_TipoArticuloId",
                table: "Articulos");

            migrationBuilder.DropColumn(
                name: "TipoArticuloId",
                table: "Articulos");
        }
    }
}
