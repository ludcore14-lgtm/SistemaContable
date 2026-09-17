using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAsientoAnulacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Anulado",
                table: "AsientosContables",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AnuladoPor",
                table: "AsientosContables",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaAnulacionUtc",
                table: "AsientosContables",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "AsientosContables",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Anulado",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "AnuladoPor",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "FechaAnulacionUtc",
                table: "AsientosContables");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "AsientosContables");
        }
    }
}
