using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddRhJerarquiaEmpleados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Nivel",
                table: "RhPuestos",
                type: "int",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<Guid>(
                name: "PuestoSuperiorId",
                table: "RhPuestos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "JefeEmpleadoId",
                table: "RhEmpleados",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RhPuestos_EmpresaId_PuestoSuperiorId",
                table: "RhPuestos",
                columns: new[] { "EmpresaId", "PuestoSuperiorId" });

            migrationBuilder.CreateIndex(
                name: "IX_RhEmpleados_EmpresaId_JefeEmpleadoId",
                table: "RhEmpleados",
                columns: new[] { "EmpresaId", "JefeEmpleadoId" });

            migrationBuilder.AddForeignKey(
                name: "FK_RhEmpleados_RhEmpleados_EmpresaId_JefeEmpleadoId",
                table: "RhEmpleados",
                columns: new[] { "EmpresaId", "JefeEmpleadoId" },
                principalTable: "RhEmpleados",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RhPuestos_RhPuestos_EmpresaId_PuestoSuperiorId",
                table: "RhPuestos",
                columns: new[] { "EmpresaId", "PuestoSuperiorId" },
                principalTable: "RhPuestos",
                principalColumns: new[] { "EmpresaId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RhEmpleados_RhEmpleados_EmpresaId_JefeEmpleadoId",
                table: "RhEmpleados");

            migrationBuilder.DropForeignKey(
                name: "FK_RhPuestos_RhPuestos_EmpresaId_PuestoSuperiorId",
                table: "RhPuestos");

            migrationBuilder.DropIndex(
                name: "IX_RhPuestos_EmpresaId_PuestoSuperiorId",
                table: "RhPuestos");

            migrationBuilder.DropIndex(
                name: "IX_RhEmpleados_EmpresaId_JefeEmpleadoId",
                table: "RhEmpleados");

            migrationBuilder.DropColumn(
                name: "Nivel",
                table: "RhPuestos");

            migrationBuilder.DropColumn(
                name: "PuestoSuperiorId",
                table: "RhPuestos");

            migrationBuilder.DropColumn(
                name: "JefeEmpleadoId",
                table: "RhEmpleados");
        }
    }
}
