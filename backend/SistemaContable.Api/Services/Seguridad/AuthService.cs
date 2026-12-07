using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Seguridad;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class AuthService : IAuthService
{
    private static readonly SemaphoreSlim SesionGate = new(1,1);
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        ApplicationDbContext dbContext,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var identificador = (request.NombreUsuario ?? request.Correo ?? string.Empty).Trim().ToLowerInvariant();
        if (identificador.Length == 0) return null;

        var candidatos = await _dbContext.Usuarios
            .AsNoTracking()
            .Where(x =>
                (request.EmpresaId.HasValue && x.EmpresaId == request.EmpresaId.Value) &&
                (x.NombreUsuario.ToLower() == identificador ||
                 (x.Correo != null && x.Correo.ToLower() == identificador)))
            .Take(2).ToListAsync(cancellationToken);
        if (candidatos.Count == 0)
            candidatos = await _dbContext.Usuarios.AsNoTracking()
                .Where(x => x.EmpresaId == null && x.EsSuperUsuario &&
                    (x.NombreUsuario.ToLower() == identificador || (x.Correo != null && x.Correo.ToLower() == identificador)))
                .Take(2).ToListAsync(cancellationToken);
        // Never choose a row by password or arbitrary ordering when aliases collide.
        var usuario = candidatos.Count == 1 ? candidatos[0] : null;

        if (usuario is null)
        {
            if (request.EmpresaId.HasValue) throw LoginDenegadoException.SinEmpresa();
            return null;
        }

        // Serialize attempts on this row: simultaneous failures must not lose increments.
        await using (var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            usuario = await _dbContext.Usuarios.FromSqlInterpolated($"SELECT * FROM Usuarios WITH (UPDLOCK, ROWLOCK) WHERE Id = {usuario.Id}")
                .AsNoTracking().SingleAsync(cancellationToken);
            if (!(usuario.EmpresaId == request.EmpresaId && request.EmpresaId.HasValue) &&
                !(usuario.EmpresaId == null && usuario.EsSuperUsuario)) return null;
            var now = DateTimeOffset.UtcNow;
            if (!usuario.Activo) return null;
            if (usuario.Bloqueado && (usuario.BloqueadoHastaUtc == null || usuario.BloqueadoHastaUtc > now)) throw LoginDenegadoException.Bloqueado();
            var intentosPrevios = usuario.Bloqueado ? 0 : usuario.IntentosFallidos;
            if (!_passwordService.VerifyPassword(request.Password, usuario.PasswordHash))
            {
                var intentos = Math.Min(intentosPrevios + 1, 3);
                var bloqueado = intentos >= 3;
                DateTimeOffset? hasta = bloqueado && usuario.EsSuperUsuario ? now.AddMinutes(15) : null;
                await _dbContext.Usuarios.Where(x => x.Id == usuario.Id).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.IntentosFallidos, intentos).SetProperty(x => x.Bloqueado, bloqueado)
                    .SetProperty(x => x.BloqueadoHastaUtc, hasta), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                if (bloqueado) throw LoginDenegadoException.Bloqueado();
                return null;
            }
            await _dbContext.Usuarios.Where(x => x.Id == usuario.Id).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IntentosFallidos, 0).SetProperty(x => x.Bloqueado, false)
                .SetProperty(x => x.BloqueadoHastaUtc, (DateTimeOffset?)null), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var empresas = await (
            from usuarioEmpresa in _dbContext.UsuarioEmpresas.AsNoTracking()
            join empresa in _dbContext.Empresas.AsNoTracking()
                on usuarioEmpresa.EmpresaId equals empresa.Id
            where usuarioEmpresa.UsuarioId == usuario.Id
                  && (usuario.EmpresaId == null && usuario.EsSuperUsuario || usuarioEmpresa.EmpresaId == usuario.EmpresaId)
                  && usuarioEmpresa.Activo
                  && empresa.Activa
            orderby empresa.Nombre
            select new EmpresaUsuarioResponse
            {
                Id = empresa.Id,
                Nombre = empresa.Nombre
            })
            .ToListAsync(cancellationToken);

        if (usuario.EsSuperUsuario && usuario.EmpresaId == null)
            empresas = await _dbContext.Empresas.AsNoTracking().Where(x => x.Activa)
                .OrderBy(x => x.Nombre).Select(x => new EmpresaUsuarioResponse { Id = x.Id, Nombre = x.Nombre }).ToListAsync(cancellationToken);

        SeleccionarEmpresaResponse? seleccion = null;
        if (request.EmpresaId.HasValue)
        {
            seleccion = await SeleccionarEmpresaAsync(usuario.Id, new SeleccionarEmpresaRequest { EmpresaId = request.EmpresaId.Value }, cancellationToken);
            if (seleccion == null) throw LoginDenegadoException.SinEmpresa();
        }
        await SesionGate.WaitAsync(cancellationToken);
        try {
        JwtTokenService.NuevaSesion(usuario.Id);
        if (request.EmpresaId.HasValue)
            seleccion = await SeleccionarEmpresaAsync(usuario.Id, new SeleccionarEmpresaRequest { EmpresaId = request.EmpresaId.Value }, cancellationToken);
        var token = seleccion?.Token ?? _jwtTokenService.GenerateToken(usuario);

        return new LoginResponse
        {
            UsuarioId = usuario.Id,
            Nombre = usuario.Nombre,
            Correo = usuario.Correo,
            NombreUsuario = usuario.NombreUsuario,
            EsSuperUsuario = usuario.EsSuperUsuario,
            EsPropietario = usuario.EsPropietario,
            Token = token,
            EmpresaId = seleccion?.EmpresaId,
            Permisos = seleccion?.Permisos ?? [],
            Empresas = empresas
        };
        } finally { SesionGate.Release(); }
    }

    public async Task<SeleccionarEmpresaResponse?> SeleccionarEmpresaAsync(
        Guid usuarioId,
        SeleccionarEmpresaRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == usuarioId && x.Activo && (!x.Bloqueado || (x.BloqueadoHastaUtc != null && x.BloqueadoHastaUtc <= DateTimeOffset.UtcNow)),
                cancellationToken);

        if (usuario is null || (usuario.EmpresaId != request.EmpresaId && !(usuario.EmpresaId == null && usuario.EsSuperUsuario)))
        {
            return null;
        }

        var usuarioEmpresa = await _dbContext.UsuarioEmpresas
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.UsuarioId == usuarioId
                     && x.EmpresaId == request.EmpresaId
                     && x.Activo,
                cancellationToken);

        if (usuarioEmpresa is null && !usuario.EsSuperUsuario)
        {
            return null;
        }

        var empresa = await _dbContext.Empresas
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == request.EmpresaId && x.Activa,
                cancellationToken);

        if (empresa is null)
        {
            return null;
        }

        var usuarioEmpresaId = usuarioEmpresa?.Id ?? Guid.Empty;
        var roles = await (
            from usuarioEmpresaRol in _dbContext.UsuarioEmpresaRoles.AsNoTracking()
            join rol in _dbContext.Roles.AsNoTracking()
                on usuarioEmpresaRol.RolId equals rol.Id
            where usuarioEmpresaRol.UsuarioEmpresaId == usuarioEmpresaId
                  && rol.EmpresaId == empresa.Id
                  && rol.Activo
            orderby rol.Nombre
            select rol.Nombre)
            .Distinct()
            .ToListAsync(cancellationToken);

        var permisos = await (
            from usuarioEmpresaRol in _dbContext.UsuarioEmpresaRoles.AsNoTracking()
            join rol in _dbContext.Roles.AsNoTracking()
                on usuarioEmpresaRol.RolId equals rol.Id
            join rolPermiso in _dbContext.RolPermisos.AsNoTracking()
                on rol.Id equals rolPermiso.RolId
            join permiso in _dbContext.Permisos.AsNoTracking()
                on rolPermiso.PermisoId equals permiso.Id
            where usuarioEmpresaRol.UsuarioEmpresaId == usuarioEmpresaId
                  && rol.EmpresaId == empresa.Id
                  && rol.Activo
                  && permiso.Activo
            orderby permiso.Codigo
            select permiso.Codigo)
            .Distinct()
            .ToListAsync(cancellationToken);

        permisos = permisos.Where(p => AccesoAutoservicio.Permite(usuario.TipoAcceso, p)).ToList();

        var token = _jwtTokenService.GenerateToken(
            usuario,
            empresa.Id,
            roles,
            permisos);

        return new SeleccionarEmpresaResponse
        {
            EmpresaId = empresa.Id,
            EmpresaNombre = empresa.Nombre,
            Token = token,
            Roles = roles,
            Permisos = permisos
        };
    }
}
