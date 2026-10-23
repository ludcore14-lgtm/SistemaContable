using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaContable.Api.DTOs.Seguridad;
using SistemaContable.Api.Services.Seguridad;
using SistemaContable.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ApplicationDbContext _db;

    public AuthController(IAuthService authService, ApplicationDbContext db)
    {
        _authService = authService;
        _db = db;
    }

    [AllowAnonymous]
    [HttpGet("empresas")]
    public async Task<IActionResult> EmpresasLogin(CancellationToken ct) => Ok(await _db.Empresas.AsNoTracking()
        .Where(x => x.Activa).OrderBy(x => x.Nombre).Select(x => new { x.Id, x.Nombre }).ToListAsync(ct));

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if ((string.IsNullOrWhiteSpace(request.NombreUsuario) && string.IsNullOrWhiteSpace(request.Correo)) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new
            {
                message = "El usuario y la contraseña son obligatorios."
            });
        }

        LoginResponse? response;
        try { response = await _authService.LoginAsync(request, cancellationToken); }
        catch (LoginDenegadoException ex)
        {
            return StatusCode(ex.Codigo == "usuario_bloqueado" ? 401 : 403, new { codigo = ex.Codigo, message = ex.Message });
        }

        if (response is null)
        {
            return Unauthorized(new
            {
                message = "Usuario o contraseña incorrecto."
            });
        }

        return Ok(response);
    }

    [Authorize]
    [HttpPost("seleccionar-empresa")]
    public async Task<ActionResult<SeleccionarEmpresaResponse>> SeleccionarEmpresa(
        [FromBody] SeleccionarEmpresaRequest request,
        CancellationToken cancellationToken)
    {
        var usuarioIdTexto =
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        if (!Guid.TryParse(usuarioIdTexto, out var usuarioId))
        {
            return Unauthorized(new
            {
                message = "El token del usuario no es válido."
            });
        }

        if (request.EmpresaId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "Debe seleccionar una empresa válida."
            });
        }

        var empresaSesionTexto = User.FindFirstValue("empresaId");

        if (!Guid.TryParse(empresaSesionTexto, out var empresaSesion) ||
            empresaSesion != request.EmpresaId)
        {
            return StatusCode(403, new
            {
                message = "Para elegir o cambiar de empresa, cierra sesión y selecciónala al iniciar sesión."
            });
        }

        var response = await _authService.SeleccionarEmpresaAsync(
            usuarioId,
            request,
            cancellationToken);

        if (response is null)
        {
            return Forbid();
        }

        if (!JwtTokenService.SesionValida(usuarioId, User.FindFirstValue("sid")))
            return Unauthorized(new { codigo = "sesion_reemplazada", message = "Tu sesión terminó porque se inició sesión en otro dispositivo." });
        return Ok(response);
    }
}
