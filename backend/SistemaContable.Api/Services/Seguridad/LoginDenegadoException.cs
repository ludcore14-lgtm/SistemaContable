namespace SistemaContable.Api.Services.Seguridad;

public sealed class LoginDenegadoException(string codigo, string mensaje) : Exception(mensaje)
{
    public string Codigo { get; } = codigo;
    public static LoginDenegadoException Bloqueado() => new("usuario_bloqueado", "Después de 3 intentos fallidos, tu cuenta se bloquea. Contacta al administrador para desbloquearla.");
    public static LoginDenegadoException SinEmpresa() => new("usuario_sin_empresa", "No existe usuario para esa empresa.");
}
