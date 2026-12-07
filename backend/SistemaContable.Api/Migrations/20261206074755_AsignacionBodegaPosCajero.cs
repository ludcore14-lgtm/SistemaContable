using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AsignacionBodegaPosCajero : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BodegaPosId",
                table: "UsuarioEmpresas",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioEmpresas_BodegaPosId",
                table: "UsuarioEmpresas",
                column: "BodegaPosId");

            migrationBuilder.AddForeignKey(
                name: "FK_UsuarioEmpresas_Bodegas_BodegaPosId",
                table: "UsuarioEmpresas",
                column: "BodegaPosId",
                principalTable: "Bodegas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UsuarioEmpresas_Bodegas_BodegaPosId",
                table: "UsuarioEmpresas");

            migrationBuilder.DropIndex(
                name: "IX_UsuarioEmpresas_BodegaPosId",
                table: "UsuarioEmpresas");

            migrationBuilder.DropColumn(
                name: "BodegaPosId",
                table: "UsuarioEmpresas");
        }
    }
}
