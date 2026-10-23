using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class JwtTokenService : IJwtTokenService
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, string> Sesiones = new();
    public static void NuevaSesion(Guid usuario) => Sesiones[usuario] = Guid.NewGuid().ToString("N");
    public static bool SesionValida(Guid usuario, string? sesion) => sesion != null && Sesiones.TryGetValue(usuario, out var actual) && actual == sesion;
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public string GenerateToken(
        Usuario usuario,
        Guid? empresaId = null,
        IEnumerable<string>? roles = null,
        IEnumerable<string>? permisos = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new("nombreUsuario", usuario.NombreUsuario),
            new("sid", Sesiones.GetOrAdd(usuario.Id, _ => Guid.NewGuid().ToString("N"))),
            new(ClaimTypes.Name, usuario.Nombre),
            new(
                "esSuperUsuario",
                usuario.EsSuperUsuario.ToString().ToLowerInvariant())
        };

        if (empresaId.HasValue)
        {
            claims.Add(new Claim("empresaId", empresaId.Value.ToString()));
        }

        if (roles is not null)
        {
            foreach (var rol in roles.Distinct())
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }
        }

        if (permisos is not null)
        {
            foreach (var permiso in permisos.Distinct())
            {
                claims.Add(new Claim("permiso", permiso));
            }
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_settings.Key));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
