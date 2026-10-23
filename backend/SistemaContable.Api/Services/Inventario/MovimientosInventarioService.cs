using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Inventario;

public sealed class MovimientosInventarioService(ApplicationDbContext db, ValoracionInventarioService valoracion)
{
    internal async Task DevolverCompraAsync(Guid empresa,Guid usuario,Guid movimiento,string referencia,string motivo,CancellationToken ct) {
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("Se requiere transacción.");
        var original=await db.MovimientosInventario.AsNoTracking().SingleAsync(x=>x.EmpresaId==empresa&&x.Id==movimiento,ct);
        if(original.Tipo!="Entrada"||original.BodegaDestinoId==null)throw new InvalidOperationException("La factura no está vinculada a una recepción válida.");
        var stock=await db.ExistenciasInventario.SingleAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==original.ArticuloId&&x.BodegaId==original.BodegaDestinoId,ct);
        await ReservasVenta.Validar(db,empresa,original.BodegaDestinoId!.Value,[(original.ArticuloId,original.Cantidad)],ct);if(stock.Cantidad<original.Cantidad)throw new InvalidOperationException("No hay mercancía suficiente en la bodega original para devolver la factura completa.");
        var actor=await db.Usuarios.SingleAsync(x=>x.Id==usuario&&x.Activo,ct);
        var salida=new MovimientoInventario{EmpresaId=empresa,SolicitudId=Guid.NewGuid(),Tipo="Salida",ArticuloId=original.ArticuloId,BodegaOrigenId=original.BodegaDestinoId,Cantidad=original.Cantidad,SaldoOrigen=stock.Cantidad-original.Cantidad,UsuarioId=usuario,UsuarioNombre=actor.NombreUsuario,Referencia=referencia,Motivo="Anulación factura proveedor · "+motivo};
        await valoracion.RevertirEntradaCompraAsync(original,salida,ct);stock.Cantidad-=original.Cantidad;db.MovimientosInventario.Add(salida);await db.SaveChangesAsync(ct);
    }
    internal async Task DevolverVentaAsync(Guid empresa, Guid usuario, Guid movimiento, string factura, string motivo, CancellationToken ct, decimal? cantidadDevuelta=null) {
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("La devolución requiere una transacción.");
        var original=await db.MovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==movimiento&&x.EmpresaId==empresa,ct) ?? throw new InvalidOperationException("No existe la salida vinculada.");
        if(original.Tipo!="Salida"||original.BodegaOrigenId==null||original.Referencia!=factura)throw new InvalidOperationException("La salida no corresponde a esta factura.");
        var cantidad=cantidadDevuelta??original.Cantidad;if(cantidad<=0||cantidad>original.Cantidad||decimal.Round(cantidad,4)!=cantidad)throw new ArgumentException("Cantidad de devolución inválida.");
        var actor=await db.Usuarios.SingleAsync(x=>x.Id==usuario&&x.Activo,ct);
        var stock=await db.ExistenciasInventario.SingleAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==original.ArticuloId&&x.BodegaId==original.BodegaOrigenId,ct);
        if(stock.Cantidad+cantidad>Maximo)throw new InvalidOperationException("La devolución supera la capacidad del saldo.");
        var m=new MovimientoInventario{EmpresaId=empresa,SolicitudId=Guid.NewGuid(),Tipo="Entrada",ArticuloId=original.ArticuloId,BodegaDestinoId=original.BodegaOrigenId,Cantidad=cantidad,SaldoDestino=stock.Cantidad+cantidad,UsuarioId=usuario,UsuarioNombre=actor.NombreUsuario,Referencia=factura,Motivo="Anulación de venta · "+motivo};
        await valoracion.RevertirSalidaAsync(original,m,ct);stock.Cantidad+=cantidad;db.MovimientosInventario.Add(m);await db.SaveChangesAsync(ct);
    }
    internal async Task AnularDevolucionNotaAsync(Guid empresa,Guid usuario,Guid entradaId,string nota,CancellationToken ct){
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("Se requiere una transacción.");
        var entrada=await db.MovimientosInventario.AsNoTracking().SingleAsync(x=>x.Id==entradaId&&x.EmpresaId==empresa,ct);if(entrada.Tipo!="Entrada"||entrada.BodegaDestinoId==null)throw new InvalidOperationException("La devolución no tiene bodega original.");
        await ReservasVenta.Validar(db,empresa,entrada.BodegaDestinoId.Value,[(entrada.ArticuloId,entrada.Cantidad)],ct);
        var stock=await db.ExistenciasInventario.SingleAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==entrada.ArticuloId&&x.BodegaId==entrada.BodegaDestinoId,ct);var actor=await db.Usuarios.SingleAsync(x=>x.Id==usuario&&x.Activo,ct);
        var salida=new MovimientoInventario{EmpresaId=empresa,SolicitudId=Guid.NewGuid(),Tipo="Salida",ArticuloId=entrada.ArticuloId,BodegaOrigenId=entrada.BodegaDestinoId,Cantidad=entrada.Cantidad,SaldoOrigen=stock.Cantidad-entrada.Cantidad,UsuarioId=usuario,UsuarioNombre=actor.NombreUsuario,Referencia=nota,Motivo="Anulación de devolución · "+nota};
        await valoracion.RevertirDevolucionNotaAsync(entrada,salida,ct);stock.Cantidad-=entrada.Cantidad;db.MovimientosInventario.Add(salida);await db.SaveChangesAsync(ct);
    }
    internal async Task AsegurarValoracionCompraAsync(Guid empresa,Guid usuario,Guid articulo,string referencia,CancellationToken ct,string origen="compra") {
        if(db.Database.CurrentTransaction==null)throw new InvalidOperationException("Se requiere transacción del documento.");
        if(await db.ValoracionesInventario.AnyAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==articulo,ct))return;
        var cantidad=await db.ExistenciasInventario.Where(x=>x.EmpresaId==empresa&&x.ArticuloId==articulo).SumAsync(x=>(decimal?)x.Cantidad,ct)??0;
        if(cantidad!=0)throw new InvalidOperationException("El artículo tiene existencias sin costo. Valora primero sus existencias actuales.");
        await valoracion.AbrirEnTransaccionAsync(empresa,usuario,new AperturaValoracionRequest{SolicitudId=Guid.NewGuid(),ArticuloId=articulo,CantidadEsperada=0,Costo=new(0),Motivo="Inicio de valoración desde "+origen,Referencia=referencia},ct);
    }
    private const decimal Maximo = 999999999.9999m;

    private async Task<decimal?> UltimoCostoAsync(Guid empresa, Guid articulo, CancellationToken ct)
    {
        var aperturas=db.ValoracionesInventario.AsNoTracking().Where(v=>v.EmpresaId==empresa&&v.ArticuloId==articulo).Select(v=>new{fecha=v.CreatedAtUtc,costo=(decimal?)v.CostoApertura});
        var movimientos=from m in db.MovimientosInventario.AsNoTracking() join c in db.CostosMovimientosInventario on m.Id equals c.MovimientoId where m.EmpresaId==empresa&&m.ArticuloId==articulo select new{fecha=m.CreatedAtUtc,costo=(decimal?)c.CostoAplicado};
        var correcciones=from c in db.CorreccionesCostosInventario.AsNoTracking() join v in db.ValoracionesInventario on c.ValoracionId equals v.Id where c.EmpresaId==empresa&&v.ArticuloId==articulo select new{fecha=c.CreatedAtUtc,costo=(decimal?)c.CostoNuevo};
        return await aperturas.Concat(movimientos).Concat(correcciones).OrderByDescending(x=>x.fecha).Select(x=>x.costo).FirstOrDefaultAsync(ct);
    }
    public async Task<object> OpcionesAsync(Guid empresaId, CancellationToken ct)
    {
        var articulos=await (from a in db.Articulos.AsNoTracking() join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id where a.EmpresaId==empresaId&&a.TipoProducto!="Servicio" orderby a.Codigo select new{a.Id,a.Codigo,a.Nombre,a.Activo,a.BodegaPredeterminadaId,a.TipoProducto,unidad=u.Nombre,permiteDecimales=u.PermiteDecimales,valoracionActiva=db.ValoracionesInventario.Any(v=>v.EmpresaId==empresaId&&v.ArticuloId==a.Id)}).ToListAsync(ct);
        var opcionesArticulos=new List<object>();
        foreach(var a in articulos)opcionesArticulos.Add(new{a.Id,a.Codigo,a.Nombre,a.Activo,a.BodegaPredeterminadaId,a.TipoProducto,a.unidad,a.permiteDecimales,a.valoracionActiva,ultimoCostoGTQ=await UltimoCostoAsync(empresaId,a.Id,ct)});
        return new{articulos=opcionesArticulos,bodegas=await db.Bodegas.AsNoTracking().Where(x=>x.EmpresaId==empresaId).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Activo}).ToListAsync(ct)};
    }

    public async Task<object> ExistenciasAsync(Guid empresaId, Guid? articuloId, Guid? bodegaId, CancellationToken ct) {
        var reservas=await ReservasVenta.Consultar(db,empresaId,ct);var rows=await (from ab in db.ArticulosBodegas.AsNoTracking()
               join a in db.Articulos on ab.ArticuloId equals a.Id
               join b in db.Bodegas on ab.BodegaId equals b.Id
               join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id
               join s in db.ExistenciasInventario on new { ab.EmpresaId, ab.ArticuloId, ab.BodegaId } equals new { s.EmpresaId, s.ArticuloId, s.BodegaId } into saldos
               from s in saldos.DefaultIfEmpty()
               where ab.EmpresaId == empresaId && (articuloId == null || ab.ArticuloId == articuloId) && (bodegaId == null || ab.BodegaId == bodegaId)
               orderby a.Codigo, b.Codigo
               select new { ab.ArticuloId, articulo = a.Nombre, codigo = a.Codigo, ab.BodegaId, bodega = b.Nombre, unidad = u.Nombre, cantidad = s == null ? 0 : s.Cantidad }).ToListAsync(ct);return rows.Select(x=>new{x.ArticuloId,x.articulo,x.codigo,x.BodegaId,x.bodega,x.unidad,x.cantidad,comprometido=reservas.GetValueOrDefault((x.ArticuloId,x.BodegaId)),disponible=x.cantidad-reservas.GetValueOrDefault((x.ArticuloId,x.BodegaId))});
    }

    public async Task<object> HistorialAsync(Guid empresaId, Guid? articuloId, Guid? bodegaId, int pagina, CancellationToken ct, bool soloAjustes = false)
    {
        if (pagina < 1 || pagina > 1000000) throw new ArgumentException("La página no es válida.");
        var query = db.MovimientosInventario.AsNoTracking().Where(x => x.EmpresaId == empresaId && (!soloAjustes || x.EsAjuste) &&
            (articuloId == null || x.ArticuloId == articuloId) && (bodegaId == null || x.BodegaOrigenId == bodegaId || x.BodegaDestinoId == bodegaId));
        var total = await query.CountAsync(ct);
        var items = await (from m in query
            join a in db.Articulos on m.ArticuloId equals a.Id
            join u in db.UnidadesMedida on a.UnidadMedidaId equals u.Id
            orderby m.Numero descending
            select new { m.Id, m.Numero, fecha = m.CreatedAtUtc, m.Tipo, m.EsAjuste, m.ArticuloId, articulo = a.Nombre, codigo = a.Codigo, unidad = u.Nombre,
                m.BodegaOrigenId, origen = db.Bodegas.Where(b => b.Id == m.BodegaOrigenId).Select(b => b.Nombre).FirstOrDefault(),
                m.BodegaDestinoId, destino = db.Bodegas.Where(b => b.Id == m.BodegaDestinoId).Select(b => b.Nombre).FirstOrDefault(),
                m.Cantidad, m.SaldoOrigen, m.SaldoDestino, m.Motivo, m.Referencia, usuario = m.UsuarioNombre })
            .Skip((pagina - 1) * 50).Take(50).ToListAsync(ct);
        return new { total, pagina, tamanoPagina = 50, items };
    }

    public async Task<MovimientoInventario> RegistrarAsync(Guid empresaId, Guid usuarioId, MovimientoInventarioRequest input, CancellationToken ct, Guid? ordenReserva=null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        // Una sola escritura de inventario por empresa; cubre también filas de saldo aún inexistentes.
        var recurso = "inventario-movimientos-" + empresaId;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;", ct);
        if(input.UsarUltimoCosto&&input.Tipo=="Entrada"){
            var previo=await db.MovimientosInventario.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresaId&&x.SolicitudId==input.SolicitudId,ct);
            var costo=previo==null?await UltimoCostoAsync(empresaId,input.ArticuloId,ct):await db.CostosMovimientosInventario.Where(x=>x.MovimientoId==previo.Id).Select(x=>x.CostoEntrada).SingleOrDefaultAsync(ct);
            if(costo==null)throw new InvalidOperationException("Este artículo no tiene costo registrado. Registra primero su costo inicial en Costos y valoración.");
            input.Costo=new CostoInventarioInput(costo.Value);
        }
        var movimiento = await RegistrarEnTransaccionAsync(empresaId, usuarioId, input, ct);
        await tx.CommitAsync(ct);
        return movimiento;
    }

    // Solo para documentos compuestos que ya poseen la transacción y el bloqueo de inventario.
    internal async Task<MovimientoInventario> RegistrarEnTransaccionAsync(Guid empresaId, Guid usuarioId, MovimientoInventarioRequest input, CancellationToken ct, Guid? ordenReserva=null, bool contabilizar=true, decimal? valorExacto=null)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Se requiere una transacción de inventario.");
        if (input.SolicitudId == Guid.Empty || input.ArticuloId == Guid.Empty) throw new ArgumentException("Selecciona un artículo y vuelve a intentar el registro.");
        if (input.Cantidad <= 0 || input.Cantidad > Maximo || decimal.Round(input.Cantidad, 4) != input.Cantidad)
            throw new ArgumentException("La cantidad debe ser positiva y tener como máximo cuatro decimales.");
        if (string.IsNullOrWhiteSpace(input.Motivo) || input.Motivo.Trim().Length > 300 || (input.Referencia?.Trim().Length ?? 0) > 100)
            throw new ArgumentException("Indica un motivo de hasta 300 caracteres y una referencia de hasta 100.");
        var valido = input.Tipo switch
        {
            "Entrada" => input.BodegaOrigenId == null && input.BodegaDestinoId.HasValue,
            "Salida" => input.BodegaOrigenId.HasValue && input.BodegaDestinoId == null,
            "Traslado" => input.BodegaOrigenId.HasValue && input.BodegaDestinoId.HasValue && input.BodegaOrigenId != input.BodegaDestinoId,
            _ => false
        };
        if (!valido) throw new ArgumentException("Revisa el tipo y las bodegas. Un traslado requiere dos bodegas diferentes.");

        var previo = await db.MovimientosInventario.SingleOrDefaultAsync(x => x.EmpresaId == empresaId && x.SolicitudId == input.SolicitudId, ct);
        if (previo != null)
        {
            if (previo.EsAjuste || previo.UsuarioId != usuarioId || previo.Tipo != input.Tipo || previo.ArticuloId != input.ArticuloId || previo.BodegaOrigenId != input.BodegaOrigenId ||
                previo.BodegaDestinoId != input.BodegaDestinoId || previo.Cantidad != input.Cantidad || previo.Motivo != input.Motivo.Trim() || previo.Referencia != (input.Referencia?.Trim() ?? ""))
                throw new InvalidOperationException("Esta solicitud ya se utilizó con otros datos. Recarga el formulario.");
            await valoracion.ValidarReintentoAsync(previo.Id, input.Costo, ct);
            return previo;
        }
        if (!await db.Empresas.AnyAsync(x => x.Id == empresaId && x.Activa, ct)) throw new InvalidOperationException("La empresa no está activa.");
        var usuario = await db.Usuarios.SingleOrDefaultAsync(x => x.Id == usuarioId && x.Activo, ct)
            ?? throw new InvalidOperationException("El usuario no está activo.");
        var articulo = await db.Articulos.SingleOrDefaultAsync(x => x.Id == input.ArticuloId && x.EmpresaId == empresaId && x.Activo, ct)
            ?? throw new InvalidOperationException("El artículo debe estar activo y pertenecer a la empresa.");
        var unidad = await db.UnidadesMedida.SingleOrDefaultAsync(x => x.Id == articulo.UnidadMedidaId && x.EmpresaId == empresaId && x.Activo, ct);
        if (articulo.TipoProducto=="Servicio")throw new InvalidOperationException("Los servicios no tienen entradas, salidas ni existencias de inventario.");
        if (!CatalogoInventarioService.TipoProductoValido(articulo.TipoProducto) ||
            unidad is null){
            throw new InvalidOperationException("Completa el tipo de producto y activa su unidad de medida antes de registrar movimientos.");}
        if (!unidad.PermiteDecimales && decimal.Truncate(input.Cantidad) != input.Cantidad){
            throw new ArgumentException($"La unidad de medida {unidad.Nombre} no permite cantidades decimales.");}
        var ids = new[] { input.BodegaOrigenId, input.BodegaDestinoId }.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        if (await db.Bodegas.CountAsync(x => ids.Contains(x.Id) && x.EmpresaId == empresaId && x.Activo, ct) != ids.Length)
            throw new InvalidOperationException("Las bodegas deben estar activas y pertenecer a la empresa.");
        var saldos = await db.ExistenciasInventario.Where(x => x.EmpresaId == empresaId && x.ArticuloId == input.ArticuloId && ids.Contains(x.BodegaId)).ToListAsync(ct);
        foreach (var id in ids)
        {
            if (!saldos.Any(x => x.BodegaId == id))
            {
                var nuevo = new ExistenciaInventario { EmpresaId = empresaId, ArticuloId = input.ArticuloId, BodegaId = id };
                db.ExistenciasInventario.Add(nuevo); saldos.Add(nuevo);
            }
            if (!await db.ArticulosBodegas.AnyAsync(x => x.EmpresaId == empresaId && x.ArticuloId == input.ArticuloId && x.BodegaId == id, ct))
                db.ArticulosBodegas.Add(new ArticuloBodega { EmpresaId = empresaId, ArticuloId = input.ArticuloId, BodegaId = id });
        }
        var origen = saldos.SingleOrDefault(x => x.BodegaId == input.BodegaOrigenId);
        var destino = saldos.SingleOrDefault(x => x.BodegaId == input.BodegaDestinoId);
        if(origen!=null)await ReservasVenta.Validar(db,empresaId,input.BodegaOrigenId!.Value,[(input.ArticuloId,input.Cantidad)],ct,ordenReserva);
        if (origen != null && origen.Cantidad < input.Cantidad) throw new InvalidOperationException("Existencias insuficientes en la bodega de origen.");
        if (destino != null && destino.Cantidad + input.Cantidad > Maximo) throw new InvalidOperationException("El saldo excedería el máximo permitido.");
        if (origen != null) origen.Cantidad -= input.Cantidad;
        if (destino != null) destino.Cantidad += input.Cantidad;
        var movimiento = new MovimientoInventario
        {
            EmpresaId = empresaId, SolicitudId = input.SolicitudId, Tipo = input.Tipo, ArticuloId = input.ArticuloId,
            BodegaOrigenId = input.BodegaOrigenId, BodegaDestinoId = input.BodegaDestinoId, Cantidad = input.Cantidad,
            SaldoOrigen = origen?.Cantidad, SaldoDestino = destino?.Cantidad, Motivo = input.Motivo.Trim(), Referencia = input.Referencia?.Trim() ?? "",
            UsuarioId = usuarioId, UsuarioNombre = usuario.NombreUsuario
        };
        await valoracion.AplicarAsync(movimiento, input.Costo, ct, contabilizar, valorExacto);
        db.MovimientosInventario.Add(movimiento);
        await db.SaveChangesAsync(ct);
        return movimiento;
    }
}
