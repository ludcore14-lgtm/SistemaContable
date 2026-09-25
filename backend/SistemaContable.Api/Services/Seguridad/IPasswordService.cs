namespace SistemaContable.Api.Services.Seguridad;

public interface IPasswordService
{
    string HashPassword(string password);

    bool VerifyPassword(string password, string passwordHash);
}