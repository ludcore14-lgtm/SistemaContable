using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Seguridad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class InicializacionSeguridadService
    : IInicializacionSeguridadService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordService _passwordService;

    public InicializacionSeguridadService(
        ApplicationDbContext dbContext,
        IPasswordService passwordService)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
    }

    public async Task<bool> CrearAdministradorInicialAsync(
        CrearAdministradorInicialRequest request,
        CancellationToken cancellationToken = default)
    {
        // Este proceso solamente puede ejecutarse cuando
        // todavía no existe ningún usuario.
        if (await _dbContext.Usuarios.AnyAsync(cancellationToken))
        {
            return false;
        }

        var empresa = await _dbContext.Empresas
            .FirstOrDefaultAsync(
                x => x.Id == request.EmpresaId && x.Activa,
                cancellationToken);

        if (empresa is null)
        {
            return false;
        }

        var nombre = request.Nombre.Trim();
        var correo = request.Correo.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(nombre) ||
            string.IsNullOrWhiteSpace(correo) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return false;
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var usuario = new Usuario
        {
            EmpresaId = empresa.Id,
            Id = Guid.NewGuid(),
            Nombre = nombre,
            NombreUsuario = "admin",
            Correo = correo,
            PasswordHash = _passwordService.HashPassword(
                request.Password),
            Activo = true
        };

        var usuarioEmpresa = new UsuarioEmpresa
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuario.Id,
            EmpresaId = empresa.Id,
            Activo = true
        };

        var rolAdministrador = new Rol
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresa.Id,
            Nombre = "Administrador",
            Descripcion = "Administrador general de la empresa.",
            Activo = true
        };

        var usuarioEmpresaRol = new UsuarioEmpresaRol
        {
            UsuarioEmpresaId = usuarioEmpresa.Id,
            RolId = rolAdministrador.Id
        };

        _dbContext.Usuarios.Add(usuario);
        _dbContext.UsuarioEmpresas.Add(usuarioEmpresa);
        _dbContext.Roles.Add(rolAdministrador);
        _dbContext.UsuarioEmpresaRoles.Add(usuarioEmpresaRol);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}
