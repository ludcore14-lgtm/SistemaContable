using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class TiendaOfertasConectores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "TiendaClienteId",
                table: "PedidosTienda",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "ClienteCorreo",
                table: "PedidosTienda",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ClienteNombre",
                table: "PedidosTienda",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ClienteTelefono",
                table: "PedidosTienda",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Origen",
                table: "PedidosTienda",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "OfertasTienda",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TipoArticuloId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PorcentajeDescuento = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    DesdeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    HastaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfertasTienda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OfertasTienda_Articulos_ArticuloId",
                        column: x => x.ArticuloId,
                        principalTable: "Articulos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OfertasTienda_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OfertasTienda_TiposArticulo_TipoArticuloId",
                        column: x => x.TipoArticuloId,
                        principalTable: "TiposArticulo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TiendaIntegraciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApiKeyHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    UltimoUsoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TiendaIntegraciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TiendaIntegraciones_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PedidosTienda_EmpresaId_ReferenciaERP",
                table: "PedidosTienda",
                columns: new[] { "EmpresaId", "ReferenciaERP" },
                unique: true,
                filter: "[ReferenciaERP] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfertasTienda_ArticuloId",
                table: "OfertasTienda",
                column: "ArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_OfertasTienda_EmpresaId_ArticuloId",
                table: "OfertasTienda",
                columns: new[] { "EmpresaId", "ArticuloId" },
                unique: true,
                filter: "[ArticuloId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfertasTienda_EmpresaId_TipoArticuloId",
                table: "OfertasTienda",
                columns: new[] { "EmpresaId", "TipoArticuloId" },
                unique: true,
                filter: "[TipoArticuloId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfertasTienda_TipoArticuloId",
                table: "OfertasTienda",
                column: "TipoArticuloId");

            migrationBuilder.CreateIndex(
                name: "IX_TiendaIntegraciones_ApiKeyHash",
                table: "TiendaIntegraciones",
                column: "ApiKeyHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TiendaIntegraciones_EmpresaId",
                table: "TiendaIntegraciones",
                column: "EmpresaId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OfertasTienda");

            migrationBuilder.DropTable(
                name: "TiendaIntegraciones");

            migrationBuilder.DropIndex(
                name: "IX_PedidosTienda_EmpresaId_ReferenciaERP",
                table: "PedidosTienda");

            migrationBuilder.DropColumn(
                name: "ClienteCorreo",
                table: "PedidosTienda");

            migrationBuilder.DropColumn(
                name: "ClienteNombre",
                table: "PedidosTienda");

            migrationBuilder.DropColumn(
                name: "ClienteTelefono",
                table: "PedidosTienda");

            migrationBuilder.DropColumn(
                name: "Origen",
                table: "PedidosTienda");

            migrationBuilder.AlterColumn<Guid>(
                name: "TiendaClienteId",
                table: "PedidosTienda",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
