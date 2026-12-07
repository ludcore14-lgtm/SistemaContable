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
    private readonly IConfiguration _config;

    public AuthController(IAuthService authService, ApplicationDbContext db, IConfiguration config)
    {
        _authService = authService;
        _db = db;
        _config = config;
    }

    [AllowAnonymous]
    [HttpGet("empresas")]
    public IActionResult EmpresasLogin() { Response.Headers.CacheControl = "no-store"; return Ok(Array.Empty<object>()); }

    [AllowAnonymous, HttpGet("institucion/{codigo}")]
    public async Task<IActionResult> ResolverInstitucion(string codigo, CancellationToken ct) {
        Response.Headers.CacheControl = "no-store";
        var normalizado = CodigoInstitucion.Normalizar(codigo);
        if (!CodigoInstitucion.Valido(normalizado)) return NotFound(new { message = "No se encontró una institución disponible con ese identificador." });
        var local = await _db.Empresas.AsNoTracking().SingleOrDefaultAsync(x => x.Activa && x.CodigoInstitucion == normalizado, ct);
        if (local != null) return Ok(new { local.Id, local.Nombre, codigo = local.CodigoInstitucion, codigoAcceso = local.CodigoInstitucion, apiUrl = (string?)null });
        // Only operator-controlled HTTPS destinations are accepted. Query parameters never select an API URL.
        var remoto = _config.GetSection("Instituciones:Remotas").GetChildren().SingleOrDefault(x => CodigoInstitucion.Normalizar(x["Codigo"]) == normalizado && x["Activa"] == "true");
        if (remoto != null && Guid.TryParse(remoto["EmpresaId"], out var id) && Uri.TryCreate(remoto["ApiUrl"], UriKind.Absolute, out var api) && api.Scheme == "https" && string.IsNullOrEmpty(api.UserInfo) && string.IsNullOrEmpty(api.Query) && string.IsNullOrEmpty(api.Fragment)) {
            var codigoAcceso = CodigoInstitucion.Normalizar(remoto["CodigoAcceso"] ?? normalizado);
            if (CodigoInstitucion.Valido(codigoAcceso) && !string.IsNullOrWhiteSpace(remoto["Nombre"]))
                return Ok(new { id, nombre = remoto["Nombre"], codigo = normalizado, codigoAcceso, apiUrl = api.AbsoluteUri.TrimEnd('/') });
        }
        return NotFound(new { message = "No se encontró una institución disponible con ese identificador." });
    }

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

        if (!string.IsNullOrWhiteSpace(request.CodigoInstitucion)) {
            var codigo = CodigoInstitucion.Normalizar(request.CodigoInstitucion);
            var empresa = await _db.Empresas.AsNoTracking().SingleOrDefaultAsync(x => x.Activa && x.CodigoInstitucion == codigo, cancellationToken);
            if (empresa == null || request.EmpresaId.HasValue && request.EmpresaId != empresa.Id)
                return Unauthorized(new { message = "No se pudo iniciar sesión en esa institución con los datos indicados." });
            request.EmpresaId = empresa.Id;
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
