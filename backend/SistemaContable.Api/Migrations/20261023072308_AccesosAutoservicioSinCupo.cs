using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AccesosAutoservicioSinCupo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TipoAcceso",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);
            // Only linked, limited RH accounts are migrated; administrators and mixed roles stay operators.
            migrationBuilder.Sql(@"UPDATE u SET TipoAcceso = 1 FROM Usuarios u
WHERE u.EsPropietario = 0 AND u.EsSuperUsuario = 0
AND EXISTS (SELECT 1 FROM RhConfiguracionesEmpleados c WHERE c.UsuarioId=u.Id AND c.EmpresaId=u.EmpresaId)
AND EXISTS (SELECT 1 FROM UsuarioEmpresas m JOIN UsuarioEmpresaRoles ur ON ur.UsuarioEmpresaId=m.Id
 JOIN Roles r ON r.Id=ur.RolId JOIN RolPermisos rp ON rp.RolId=r.Id JOIN Permisos p ON p.Id=rp.PermisoId
 WHERE m.UsuarioId=u.Id AND m.EmpresaId=u.EmpresaId AND m.Activo=1 AND r.EmpresaId=m.EmpresaId AND r.Activo=1 AND p.Activo=1 AND p.Codigo IN ('rh.portal','rh.jefe'))
AND NOT EXISTS (SELECT 1 FROM UsuarioEmpresas m JOIN UsuarioEmpresaRoles ur ON ur.UsuarioEmpresaId=m.Id
 JOIN Roles r ON r.Id=ur.RolId JOIN RolPermisos rp ON rp.RolId=r.Id JOIN Permisos p ON p.Id=rp.PermisoId
 WHERE m.UsuarioId=u.Id AND m.EmpresaId=u.EmpresaId AND m.Activo=1 AND r.EmpresaId=m.EmpresaId AND r.Activo=1 AND p.Activo=1 AND p.Codigo NOT IN ('rh.portal','rh.jefe'));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoAcceso",
                table: "Usuarios");
        }
    }
}
