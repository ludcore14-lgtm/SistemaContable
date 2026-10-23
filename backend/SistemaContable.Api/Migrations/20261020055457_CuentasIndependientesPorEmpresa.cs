using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class CuentasIndependientesPorEmpresa : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Usuarios_Correo",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios");

            migrationBuilder.AddColumn<Guid>(
                name: "EmpresaId",
                table: "Usuarios",
                type: "uniqueidentifier",
                nullable: true);

            // Keep the original identifier for one membership and clone the account for
            // every other company. Membership identifiers (and their roles) stay intact.
            migrationBuilder.Sql("""
                -- Existing superusers could access every company. Preserve that access
                -- as independent accounts too, rather than retaining a shared identity.
                INSERT UsuarioEmpresas(Id, UsuarioId, EmpresaId, Activo, CreatedAtUtc)
                SELECT NEWID(), u.Id, e.Id, 1, SYSUTCDATETIME()
                FROM Usuarios u CROSS JOIN Empresas e
                WHERE u.EsSuperUsuario = 1 AND NOT EXISTS (
                    SELECT 1 FROM UsuarioEmpresas m WHERE m.UsuarioId = u.Id AND m.EmpresaId = e.Id);
                CREATE TABLE #CuentasEmpresa (Anterior uniqueidentifier NOT NULL, Empresa uniqueidentifier NOT NULL, Nuevo uniqueidentifier NOT NULL);
                INSERT #CuentasEmpresa (Anterior, Empresa, Nuevo)
                SELECT UsuarioId, EmpresaId, CASE WHEN rn = 1 THEN UsuarioId ELSE NEWID() END
                FROM (SELECT ue.UsuarioId, ue.EmpresaId,
                      ROW_NUMBER() OVER(PARTITION BY ue.UsuarioId ORDER BY ue.Activo DESC, ue.EmpresaId) rn
                      FROM UsuarioEmpresas ue JOIN Usuarios u ON u.Id = ue.UsuarioId
                      ) miembros;

                INSERT Usuarios (Id, EmpresaId, Nombre, Apellidos, NombreUsuario, Correo, Area,
                    PasswordHash, Activo, EsSuperUsuario, IntentosFallidos, Bloqueado, BloqueadoHastaUtc, CreatedAtUtc, UpdatedAtUtc)
                SELECT m.Nuevo, m.Empresa, u.Nombre, u.Apellidos, u.NombreUsuario, u.Correo, u.Area,
                    u.PasswordHash, u.Activo, u.EsSuperUsuario, u.IntentosFallidos, u.Bloqueado, u.BloqueadoHastaUtc, u.CreatedAtUtc, u.UpdatedAtUtc
                FROM #CuentasEmpresa m JOIN Usuarios u ON u.Id = m.Anterior WHERE m.Nuevo <> m.Anterior;

                UPDATE u SET EmpresaId = m.Empresa FROM Usuarios u JOIN #CuentasEmpresa m ON m.Nuevo = u.Id AND m.Anterior = u.Id;

                DECLARE @sql nvarchar(max) = N'';
                SELECT @sql = @sql + N'UPDATE t SET ' + QUOTENAME(c.name) + N' = m.Nuevo FROM '
                    + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N' t JOIN #CuentasEmpresa m ON t.'
                    + QUOTENAME(c.name) + N' = m.Anterior AND t.EmpresaId = m.Empresa WHERE m.Anterior <> m.Nuevo;'
                FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
                JOIN sys.columns c ON c.object_id = t.object_id
                WHERE t.name <> N'Usuarios' AND c.system_type_id = 36
                    AND EXISTS (SELECT 1 FROM sys.columns ec WHERE ec.object_id = t.object_id AND ec.name = N'EmpresaId')
                    AND (c.name LIKE N'%UsuarioId' OR EXISTS (
                        SELECT 1 FROM sys.foreign_key_columns f WHERE f.parent_object_id = c.object_id
                            AND f.parent_column_id = c.column_id AND f.referenced_object_id = OBJECT_ID(N'Usuarios')));
                EXEC sys.sp_executesql @sql;
                DROP TABLE #CuentasEmpresa;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EmpresaId_Correo",
                table: "Usuarios",
                columns: new[] { "EmpresaId", "Correo" },
                unique: true,
                filter: "[Correo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EmpresaId_NombreUsuario",
                table: "Usuarios",
                columns: new[] { "EmpresaId", "NombreUsuario" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Empresas_EmpresaId",
                table: "Usuarios",
                column: "EmpresaId",
                principalTable: "Empresas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Different passwords and identities cannot safely be merged on downgrade.
            migrationBuilder.Sql("""
                IF EXISTS(SELECT NombreUsuario FROM Usuarios GROUP BY NombreUsuario HAVING COUNT(*) > 1)
                   OR EXISTS(SELECT Correo FROM Usuarios WHERE Correo IS NOT NULL GROUP BY Correo HAVING COUNT(*) > 1)
                  THROW 51002, 'Las cuentas por empresa no pueden fusionarse al revertir. Utiliza el respaldo anterior a la migracion.', 1;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Empresas_EmpresaId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_EmpresaId_Correo",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_EmpresaId_NombreUsuario",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "EmpresaId",
                table: "Usuarios");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Correo",
                table: "Usuarios",
                column: "Correo",
                unique: true,
                filter: "[Correo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);
        }
    }
}
