using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/tienda/{codigo}")]
public sealed class TiendaPublicaController(ApplicationDbContext db, IPasswordService passwords) : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public sealed record Registro([Required, EmailAddress, MaxLength(254)] string Correo, [Required, MinLength(10), MaxLength(128)] string Password, [Required, MaxLength(160)] string Nombre, [MaxLength(40)] string? Telefono);
    public sealed record Acceso([Required, EmailAddress, MaxLength(254)] string Correo, [Required, MaxLength(128)] string Password);
    public sealed record LineaPedido([Required] Guid ArticuloId, [Range(typeof(decimal), "0.001", "999999")] decimal Cantidad);
    public sealed record NuevoPedido([Required, MinLength(1), MaxLength(50)] List<LineaPedido> Lineas, [Required, MaxLength(500)] string DireccionEntrega, [RegularExpression("GTQ|USD")] string Moneda = "GTQ");

    [HttpGet("catalogo")]
    public async Task<IActionResult> Catalogo(string codigo, CancellationToken ct)
    {
        var empresa = await db.Empresas.AsNoTracking().SingleOrDefaultAsync(e => e.Activa && e.CodigoInstitucion == codigo.ToUpper(), ct);
        if (empresa == null) return NotFound();
        var items = await db.Articulos.AsNoTracking().Where(a => a.EmpresaId == empresa.Id && a.Activo && a.TiendaVisible && a.TipoProducto == "Venta" && (a.PrecioVentaGTQ > 0 || a.PrecioVentaUSD > 0))
            .OrderBy(a => a.Nombre).Select(a => new { a.Id, a.Codigo, a.Nombre, a.ImagenDataUrl, a.PrecioVentaGTQ, a.PrecioVentaUSD, categoria = db.TiposArticulo.Where(t => t.Id == a.TipoArticuloId && t.EmpresaId == empresa.Id && t.Activo).Select(t => t.Nombre).FirstOrDefault(), unidad = db.UnidadesMedida.Where(u => u.Id == a.UnidadMedidaId).Select(u => u.Nombre).FirstOrDefault() }).ToListAsync(ct);
        return Ok(new { empresa = empresa.Nombre, codigo = empresa.CodigoInstitucion, items });
    }

    [HttpPost("clientes")]
    public async Task<IActionResult> Registrar(string codigo, Registro p, CancellationToken ct)
    {
        var empresa = await Empresa(codigo, ct); if (empresa == null) return NotFound();
        var correo = p.Correo.Trim().ToLowerInvariant();
        if (!IdentidadLocal.PasswordValida(p.Password)) return BadRequest(new { message = "La contraseña requiere al menos 10 caracteres, una mayúscula y un carácter especial." });
        if (await db.TiendaClientes.AnyAsync(x => x.EmpresaId == empresa.Id && x.Correo == correo, ct)) return Conflict(new { message = "Ya existe una cuenta de tienda con ese correo." });
        var cliente = new TiendaCliente { EmpresaId = empresa.Id, Correo = correo, Nombre = p.Nombre.Trim(), Telefono = p.Telefono?.Trim() ?? "", PasswordHash = passwords.HashPassword(p.Password) };
        return await Emitir(cliente, ct);
    }

    [HttpPost("sesion")]
    public async Task<IActionResult> Iniciar(string codigo, Acceso p, CancellationToken ct)
    {
        var empresa = await Empresa(codigo, ct); if (empresa == null) return NotFound();
        var cliente = await db.TiendaClientes.SingleOrDefaultAsync(x => x.EmpresaId == empresa.Id && x.Correo == p.Correo.Trim().ToLower(), ct);
        if (cliente == null || !passwords.VerifyPassword(p.Password, cliente.PasswordHash)) return Unauthorized(new { message = "Correo o contraseña incorrectos." });
        return await Emitir(cliente, ct);
    }

    [HttpPost("pedidos")]
    public async Task<IActionResult> CrearPedido(string codigo, NuevoPedido p, CancellationToken ct)
    {
        var (empresa, cliente) = await ClienteActual(codigo, ct); if (empresa == null || cliente == null) return Unauthorized();
        if (p.Lineas.Select(x => x.ArticuloId).Distinct().Count() != p.Lineas.Count) return BadRequest(new { message = "Quita los artículos repetidos antes de continuar." });
        var ids = p.Lineas.Select(x => x.ArticuloId).ToArray();
        var articulos = await db.Articulos.AsNoTracking().Where(a => a.EmpresaId == empresa.Id && a.Activo && a.TiendaVisible && a.TipoProducto == "Venta" && ids.Contains(a.Id)).ToListAsync(ct);
        if (articulos.Count != ids.Length) return Conflict(new { message = "Un artículo ya no está disponible en la tienda. Actualiza el catálogo." });
        var lineas = p.Lineas.Select(l => { var a = articulos.Single(x => x.Id == l.ArticuloId); var precio = p.Moneda == "USD" ? a.PrecioVentaUSD : a.PrecioVentaGTQ; return new { articuloId = a.Id, codigo = a.Codigo, nombre = a.Nombre, cantidad = l.Cantidad, precio = precio ?? 0m, importe = Math.Round(l.Cantidad * (precio ?? 0m), 2, MidpointRounding.AwayFromZero) }; }).ToList();
        if (lineas.Any(x => x.precio <= 0)) return Conflict(new { message = "Algún artículo ya no tiene precio configurado para esa moneda." });
        var pedido = new PedidoTienda { EmpresaId = empresa.Id, TiendaClienteId = cliente.Id, Numero = "WEB-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), Moneda = p.Moneda, Total = lineas.Sum(x => x.importe), LineasJson = JsonSerializer.Serialize(lineas, Json), DireccionEntrega = p.DireccionEntrega.Trim() };
        db.PedidosTienda.Add(pedido); await db.SaveChangesAsync(ct);
        return Created("", new { pedido.Numero, pedido.Estado, pedido.Total, pedido.Moneda, mensaje = "Recibimos tu pedido; la empresa confirmará disponibilidad y entrega." });
    }

    [HttpDelete("sesion")]
    public async Task<IActionResult> CerrarSesion(string codigo, CancellationToken ct)
    {
        var (_, cliente) = await ClienteActual(codigo, ct);
        if (cliente == null) return NoContent();
        cliente.TokenHash = ""; cliente.TokenHastaUtc = null;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    private Task<Empresa?> Empresa(string codigo, CancellationToken ct) => db.Empresas.AsNoTracking().SingleOrDefaultAsync(e => e.Activa && e.CodigoInstitucion == codigo.ToUpper(), ct);
    private async Task<(Empresa?, TiendaCliente?)> ClienteActual(string codigo, CancellationToken ct)
    {
        var empresa = await Empresa(codigo, ct); var token = Request.Headers.Authorization.ToString();
        if (empresa == null || !token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return (empresa, null);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token[7..].Trim())));
        var cliente = await db.TiendaClientes.SingleOrDefaultAsync(x => x.EmpresaId == empresa.Id && x.TokenHash == hash && x.TokenHastaUtc > DateTimeOffset.UtcNow, ct);
        return (empresa, cliente);
    }
    private async Task<IActionResult> Emitir(TiendaCliente cliente, CancellationToken ct)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        cliente.TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))); cliente.TokenHastaUtc = DateTimeOffset.UtcNow.AddDays(30);
        if (db.Entry(cliente).State == EntityState.Detached) db.TiendaClientes.Add(cliente);
        await db.SaveChangesAsync(ct);
        return Ok(new { token, hasta = cliente.TokenHastaUtc, cliente = new { cliente.Nombre, cliente.Correo, cliente.Telefono } });
    }
}
