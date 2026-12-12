using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Tienda;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/integraciones/tienda/v1")]
public sealed class TiendaConectorController(ApplicationDbContext db, TiendaCatalogoService catalogo) : ControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public sealed record ClienteExterno([Required, MaxLength(160)] string Nombre, [Required, EmailAddress, MaxLength(254)] string Correo, [MaxLength(40)] string? Telefono);
    public sealed record LineaExterna([Required, MaxLength(60)] string Codigo, [Range(typeof(decimal), "0.001", "999999")] decimal Cantidad);
    public sealed record PedidoExterno([Required, MaxLength(80)] string Referencia, [Required] ClienteExterno Cliente,
        [Required, MaxLength(500)] string DireccionEntrega, [RegularExpression("GTQ|USD")] string Moneda,
        [Required, MinLength(1), MaxLength(50)] List<LineaExterna> Lineas);

    [HttpGet("catalogo")]
    public async Task<IActionResult> Catalogo(CancellationToken ct)
    {
        var integracion = await Autenticar(ct); if (integracion == null) return Unauthorized(new { message = "Clave de integración inválida o desactivada." });
        integracion.UltimoUsoUtc = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct);
        return Ok(new { version = "v1", monedaPredeterminada = "GTQ", articulos = await catalogo.Listar(integracion.EmpresaId, ct) });
    }

    [HttpPost("pedidos")]
    public async Task<IActionResult> CrearPedido(PedidoExterno p, CancellationToken ct)
    {
        var integracion = await Autenticar(ct); if (integracion == null) return Unauthorized(new { message = "Clave de integración inválida o desactivada." });
        var refExt = p.Referencia.Trim();
        var referencia = integracion.Id.ToString("N") + ":" + refExt;
        var existente = await db.PedidosTienda.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == integracion.EmpresaId && x.ReferenciaERP == referencia, ct);
        if (existente != null) return Ok(new { existente.Numero, existente.Estado, existente.Total, existente.Moneda, duplicado = true });
        if (p.Lineas.Select(x => x.Codigo.Trim().ToUpperInvariant()).Distinct().Count() != p.Lineas.Count)
            return BadRequest(new { message = "Envía cada código de artículo una sola vez y suma sus cantidades." });
        var productos = await catalogo.Listar(integracion.EmpresaId, ct);
        var porCodigo = productos.ToDictionary(x => x.Codigo, StringComparer.OrdinalIgnoreCase);
        if (p.Lineas.Any(x => !porCodigo.ContainsKey(x.Codigo.Trim()))) return Conflict(new { message = "Un artículo no está publicado o ya no se encuentra en el catálogo de Kensei." });
        var lineas = p.Lineas.Select(l =>
        {
            var a = porCodigo[l.Codigo.Trim()]; var precio = p.Moneda == "USD" ? a.PrecioVentaUSD : a.PrecioVentaGTQ;
            var original = p.Moneda == "USD" ? a.PrecioOriginalUSD : a.PrecioOriginalGTQ;
            return new { articuloId = a.Id, codigo = a.Codigo, nombre = a.Nombre, cantidad = l.Cantidad, precio = precio ?? 0m,
                precioOriginal = original, descuento = a.PorcentajeOferta, oferta = a.NombreOferta,
                importe = Math.Round(l.Cantidad * (precio ?? 0m), 2, MidpointRounding.AwayFromZero) };
        }).ToList();
        if (lineas.Any(x => x.precio <= 0)) return Conflict(new { message = "Algún artículo no tiene precio configurado para esa moneda." });
        var pedido = new PedidoTienda { EmpresaId = integracion.EmpresaId, ClienteNombre = p.Cliente.Nombre.Trim(), ClienteCorreo = p.Cliente.Correo.Trim().ToLowerInvariant(),
            ClienteTelefono = p.Cliente.Telefono?.Trim() ?? "", Origen = "API externa", Numero = "EXT-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Estado = "PendienteRevision", Moneda = p.Moneda, Total = lineas.Sum(x => x.importe), LineasJson = JsonSerializer.Serialize(lineas, Json),
            DireccionEntrega = p.DireccionEntrega.Trim(), ReferenciaERP = referencia };
        db.PedidosTienda.Add(pedido); integracion.UltimoUsoUtc = DateTimeOffset.UtcNow;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            var repetido = await db.PedidosTienda.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == integracion.EmpresaId && x.ReferenciaERP == referencia, ct);
            if (repetido != null) return Ok(new { repetido.Numero, repetido.Estado, repetido.Total, repetido.Moneda, duplicado = true });
            throw;
        }
        return Created("", new { pedido.Numero, pedido.Estado, pedido.Total, pedido.Moneda, duplicado = false,
            mensaje = "Pedido recibido en Kensei. Quedó pendiente de revisión y no descontó inventario ni creó factura." });
    }

    private async Task<TiendaIntegracion?> Autenticar(CancellationToken ct)
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
        var clave = header[7..].Trim();
        if (clave.Length is < 32 or > 120) return null;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clave)));
        return await db.TiendaIntegraciones.SingleOrDefaultAsync(x => x.ApiKeyHash == hash && x.Activa && x.ApiKeyHash != "", ct);
    }
}
