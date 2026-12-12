using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/tienda")]
public sealed class TiendaConfiguracionController(ApplicationDbContext db) : ControllerBase
{
    public sealed record OfertaRequest([Required, MaxLength(100)] string Nombre, Guid? ArticuloId, Guid? TipoArticuloId,
        [Range(typeof(decimal), "1", "90")] decimal PorcentajeDescuento, DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc, bool Activa = true, Guid? Version = null);
    public sealed record ConectorRequest([Required, MaxLength(100)] string Nombre, bool Activo);

    [HttpGet("ofertas")]
    public async Task<IActionResult> Ofertas(Guid empresaId, CancellationToken ct)
    {
        var filas = await db.OfertasTienda.AsNoTracking().Where(x => x.EmpresaId == empresaId).OrderBy(x => x.Nombre)
            .Select(x => new { x.Id, x.Nombre, x.ArticuloId, x.TipoArticuloId, x.PorcentajeDescuento, x.DesdeUtc, x.HastaUtc, x.Activa, x.Version,
                articulo = db.Articulos.Where(a => a.EmpresaId == empresaId && a.Id == x.ArticuloId).Select(a => a.Codigo + " · " + a.Nombre).FirstOrDefault(),
                tipo = db.TiposArticulo.Where(t => t.EmpresaId == empresaId && t.Id == x.TipoArticuloId).Select(t => t.Nombre).FirstOrDefault() }).ToListAsync(ct);
        return Ok(filas);
    }

    [HttpPost("ofertas")]
    public Task<IActionResult> CrearOferta(Guid empresaId, OfertaRequest input, CancellationToken ct) => GuardarOferta(empresaId, null, input, ct);

    [HttpPut("ofertas/{id:guid}")]
    public Task<IActionResult> EditarOferta(Guid empresaId, Guid id, OfertaRequest input, CancellationToken ct) => GuardarOferta(empresaId, id, input, ct);

    [HttpDelete("ofertas/{id:guid}")]
    public async Task<IActionResult> DesactivarOferta(Guid empresaId, Guid id, CancellationToken ct)
    {
        var oferta = await db.OfertasTienda.SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct);
        if (oferta == null) return NotFound();
        oferta.Activa = false; oferta.Version = Guid.NewGuid(); oferta.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    private async Task<IActionResult> GuardarOferta(Guid empresaId, Guid? id, OfertaRequest input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre) || input.DesdeUtc >= input.HastaUtc || (input.ArticuloId == null) == (input.TipoArticuloId == null))
            return BadRequest(new { message = "Indica nombre, una vigencia correcta y exactamente un artículo o una categoría." });
        if (!await db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activa, ct)) return NotFound();
        if (input.ArticuloId is Guid articulo && !await db.Articulos.AnyAsync(x => x.EmpresaId == empresaId && x.Id == articulo && x.Activo && x.TiendaVisible && x.TipoProducto == "Venta", ct))
            return BadRequest(new { message = "El artículo debe estar activo, ser para venta y estar publicado en la tienda." });
        if (input.TipoArticuloId is Guid tipo && !await db.TiposArticulo.AnyAsync(x => x.EmpresaId == empresaId && x.Id == tipo && x.Activo && x.Comportamiento == "Venta", ct))
            return BadRequest(new { message = "La categoría debe estar activa y ser de artículos para venta." });
        var oferta = id == null ? new OfertaTienda { EmpresaId = empresaId } : await db.OfertasTienda.SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.Id == id, ct);
        if (oferta == null) return NotFound();
        if (id != null && input.Version != oferta.Version) return Conflict(new { message = "La oferta cambió. Actualiza la lista antes de volver a guardar." });
        var duplicada = await db.OfertasTienda.AnyAsync(x => x.EmpresaId == empresaId && x.Id != id &&
            (input.ArticuloId != null ? x.ArticuloId == input.ArticuloId : x.TipoArticuloId == input.TipoArticuloId), ct);
        if (duplicada) return Conflict(new { message = "Ya existe una oferta para ese artículo o categoría. Edita esa oferta." });
        oferta.Nombre = input.Nombre.Trim(); oferta.ArticuloId = input.ArticuloId; oferta.TipoArticuloId = input.TipoArticuloId;
        oferta.PorcentajeDescuento = input.PorcentajeDescuento; oferta.DesdeUtc = input.DesdeUtc.ToUniversalTime(); oferta.HastaUtc = input.HastaUtc.ToUniversalTime();
        oferta.Activa = input.Activa; oferta.Version = Guid.NewGuid(); oferta.UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (id == null) db.OfertasTienda.Add(oferta);
        await db.SaveChangesAsync(ct); return Ok(oferta);
    }

    [HttpGet("conector")]
    public async Task<IActionResult> LeerConector(Guid empresaId, CancellationToken ct)
    {
        var item = await db.TiendaIntegraciones.AsNoTracking().SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        return Ok(new { configurado = item != null, nombre = item?.Nombre ?? "Conector REST de Kensei", activo = item?.Activa ?? false,
            claveConfigurada = item != null && item.ApiKeyHash.Length > 0, ultimoUsoUtc = item?.UltimoUsoUtc,
            endpointCatalogo = "/api/integraciones/tienda/v1/catalogo", endpointPedidos = "/api/integraciones/tienda/v1/pedidos" });
    }

    [HttpPut("conector")]
    public async Task<IActionResult> ConfigurarConector(Guid empresaId, ConectorRequest input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Nombre)) return BadRequest(new { message = "Escribe un nombre para identificar esta conexión." });
        var item = await db.TiendaIntegraciones.SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        if (item == null) { item = new TiendaIntegracion { EmpresaId = empresaId }; db.TiendaIntegraciones.Add(item); }
        item.Nombre = input.Nombre.Trim(); item.Activa = input.Activo; item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpPost("conector/clave")]
    public async Task<IActionResult> RotarClave(Guid empresaId, CancellationToken ct)
    {
        var item = await db.TiendaIntegraciones.SingleOrDefaultAsync(x => x.EmpresaId == empresaId, ct);
        if (item == null) { item = new TiendaIntegracion { EmpresaId = empresaId, Nombre = "Conector REST de Kensei" }; db.TiendaIntegraciones.Add(item); }
        var clave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(36)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        item.ApiKeyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(clave))); item.Activa = true; item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { clave, aviso = "Copia la clave ahora; Kensei solo conserva su huella y no volverá a mostrarla." });
    }
}
