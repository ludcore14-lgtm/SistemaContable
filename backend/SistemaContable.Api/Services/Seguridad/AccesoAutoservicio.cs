using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Seguridad;

public static class AccesoAutoservicio
{
    public static bool ConsumeCupo(Usuario u) => u.Activo && !u.EsPropietario &&
        u.TipoAcceso != TipoAccesoUsuario.Empleado && u.TipoAcceso != TipoAccesoUsuario.Estudiante && u.TipoAcceso != TipoAccesoUsuario.Cajero;

    // Student routes are not available yet: no permissions are granted by reserving this type.
    public static bool Permite(TipoAccesoUsuario tipo, string permiso) => tipo switch {
        TipoAccesoUsuario.Operador => true,
        TipoAccesoUsuario.Empleado => permiso is "rh.portal" or "rh.jefe",
        TipoAccesoUsuario.Cajero => permiso == "ventas.pos.usar",
        _ => false
    };
}
