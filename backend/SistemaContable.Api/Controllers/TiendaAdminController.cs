using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:guid}/tienda/pedidos")]
public sealed class TiendaAdminController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(Guid empresaId, CancellationToken ct)
    {
        var items = await (from p in db.PedidosTienda.AsNoTracking() join c in db.TiendaClientes.AsNoTracking() on p.TiendaClienteId equals (Guid?)c.Id into clientes from c in clientes.DefaultIfEmpty() where p.EmpresaId == empresaId orderby p.CreatedAtUtc descending select new { p.Id, p.Numero, p.Estado, p.Moneda, p.Total, p.CreatedAtUtc, p.DireccionEntrega, p.LineasJson, p.Origen, p.ReferenciaERP, cliente = p.ClienteNombre != "" ? p.ClienteNombre : c == null ? "" : c.Nombre, correo = p.ClienteCorreo != "" ? p.ClienteCorreo : c == null ? "" : c.Correo, telefono = p.ClienteTelefono != "" ? p.ClienteTelefono : c == null ? "" : c.Telefono }).Take(250).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Estado(Guid empresaId, Guid id, CambiarEstado input, CancellationToken ct)
    {
        if (input.Estado is not ("Confirmado" or "Rechazado")) return BadRequest(new { message = "El estado debe ser Confirmado o Rechazado." });
        var pedido = await db.PedidosTienda.SingleOrDefaultAsync(p => p.EmpresaId == empresaId && p.Id == id, ct);
        if (pedido == null) return NotFound();
        if (pedido.Estado != "PendienteRevision") return Conflict(new { message = "El pedido ya fue revisado." });
        pedido.Estado = input.Estado; pedido.ReferenciaERP = string.IsNullOrWhiteSpace(input.ReferenciaERP) ? null : input.ReferenciaERP.Trim();
        await db.SaveChangesAsync(ct); return NoContent();
    }
    public sealed record CambiarEstado(string Estado, string? ReferenciaERP);
}
