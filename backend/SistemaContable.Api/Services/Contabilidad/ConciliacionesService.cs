using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Contabilidad;

public sealed class ConciliacionesService(ApplicationDbContext db)
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
    static string Serializar(object o) => JsonSerializer.Serialize(o, Json);
    public static string Huella(object o) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Serializar(o))));
    static void Decimal(decimal n) { if (Math.Abs(n) > 9999999999999999.99m || decimal.Round(n,2) != n) throw new ArgumentException("Importes con hasta dos decimales, dentro del límite contable."); }
    static DocumentoConciliacionRequest Documento(string s) => JsonSerializer.Deserialize<DocumentoConciliacionRequest>(s,Json)!;
    async Task<string> Actor(Guid empresa, Guid usuario, CancellationToken ct)
    {
        if (!await db.Empresas.AnyAsync(x=>x.Id==empresa && x.Activa,ct)) throw new InvalidOperationException("Empresa inactiva.");
        return await db.Usuarios.Where(x=>x.Id==usuario && x.Activo).Select(x=>x.NombreUsuario).SingleOrDefaultAsync(ct) ?? throw new InvalidOperationException("Usuario inactivo.");
    }
    async Task Bloquear(Guid empresa, CancellationToken ct)
    {
        var r="conciliaciones-"+empresa;
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={r}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r<0 THROW 51000, 'Conciliaciones ocupadas', 1;",ct);
    }
    static void Confirmacion(bool confirmar,string? esperada,string huella) { if(confirmar && esperada!=huella) throw new InvalidOperationException("La revisión cambió. Vuelve a revisar antes de confirmar."); }

    public async Task<object> Opciones(Guid empresa,CancellationToken ct) => new {
        continuidad=await db.ConciliacionesBancarias.AsNoTracking().Where(x=>x.EmpresaId==empresa && !x.Descartada).OrderByDescending(x=>x.Hasta).Select(x=>new{x.CuentaBancariaId,x.Hasta,x.SaldoFinal,x.Cerrada}).ToListAsync(ct),
        fecha=Hoy, bancos=await db.CuentasBancarias.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Alias).ToListAsync(ct),
        cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa && x.Activa && x.Tipo==TipoCuenta.Activo && (x.Codigo=="1.1.2.1" || x.Codigo.StartsWith("1.1.2.1.")) && !db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id) && !db.CuentasBancarias.Any(b=>b.CuentaContableId==x.Id)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre}).ToListAsync(ct)
    };
    public async Task<object> Bancos(Guid empresa,CancellationToken ct)=>await db.CuentasBancarias.AsNoTracking().Where(x=>x.EmpresaId==empresa).OrderBy(x=>x.Alias).Select(x=>new{x.Id,x.Banco,x.Alias,x.Moneda,x.CuentaContableId}).ToListAsync(ct);
    public async Task<object> Banco(Guid empresa,Guid usuario,CuentaBancariaRequest p,bool confirmar,CancellationToken ct)
    {
        p.Banco=p.Banco.Trim();p.Alias=p.Alias.Trim();
        if(p.SolicitudId==Guid.Empty || p.Banco.Length is 0 or >100 || p.Alias.Length is 0 or >100) throw new ArgumentException("Indica banco, alias y solicitud.");
        var hash=Huella(new{empresa,usuario,p.SolicitudId,p.CuentaContableId,p.Banco,p.Alias});
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await Bloquear(empresa,ct);
        var actor=await Actor(empresa,usuario,ct);
        var previo=await db.CuentasBancarias.SingleOrDefaultAsync(x=>x.EmpresaId==empresa && x.SolicitudId==p.SolicitudId,ct);
        if(previo!=null) { if(previo.HuellaSolicitud!=hash) throw new InvalidOperationException("Solicitud reutilizada con otros datos.");return new{registrado=true,id=previo.Id}; }
        var c=await db.CuentasContables.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa && x.Id==p.CuentaContableId && x.Activa && x.Tipo==TipoCuenta.Activo,ct);
        if(c==null || !(c.Codigo=="1.1.2.1" || c.Codigo.StartsWith("1.1.2.1.")) || await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==c.Id,ct)) throw new InvalidOperationException("Selecciona una cuenta bancaria GTQ activa de movimiento de esta empresa.");
        if(await db.CuentasBancarias.AnyAsync(x=>x.CuentaContableId==c.Id,ct)) throw new InvalidOperationException("La cuenta contable ya representa otro banco.");
        var h=Huella(new{hash,c.Id,c.Codigo,c.Nombre});Confirmacion(confirmar,p.HuellaEsperada,h);
        if(!confirmar) return new{huella=h,banco=p.Banco,alias=p.Alias,cuenta=c.Codigo+" · "+c.Nombre,moneda="GTQ"};
        var b=new CuentaBancaria{EmpresaId=empresa,CuentaContableId=c.Id,Banco=p.Banco,Alias=p.Alias,SolicitudId=p.SolicitudId,HuellaSolicitud=hash,Usuario=actor};db.CuentasBancarias.Add(b);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new{registrado=true,id=b.Id};
    }
    public sealed record LineaLibro(Guid Id,Guid AsientoId,int Numero,DateOnly Fecha,string Concepto,string? Referencia,int Linea,decimal Debe,decimal Haber,DateTimeOffset? Actualizado)
    { public decimal Importe=>Debe-Haber; }
    async Task<List<LineaLibro>> Libro(Guid empresa,Guid cuenta,DateOnly hasta,CancellationToken ct)=>await (from d in db.DetallesAsiento.AsNoTracking() join a in db.AsientosContables.AsNoTracking() on d.AsientoContableId equals a.Id where a.EmpresaId==empresa && d.CuentaContableId==cuenta && !a.Anulado && a.Fecha<=hasta orderby a.Fecha,a.Numero,d.Linea,d.Id select new LineaLibro(d.Id,a.Id,a.Numero,a.Fecha,a.Concepto,a.DocumentoReferencia,d.Linea,d.Debe,d.Haber,a.UpdatedAtUtc)).ToListAsync(ct);
    public async Task<object> ConsultarLibro(Guid empresa,Guid bancoId,DateOnly hasta,Guid? id,CancellationToken ct)
    {
        if(hasta==default || hasta>Hoy) throw new ArgumentException("Fecha de corte inválida.");
        var b=await db.CuentasBancarias.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==bancoId && x.EmpresaId==empresa,ct) ?? throw new InvalidOperationException("Banco inexistente.");
        var reservadas=(await (from r in db.ReservasConciliacion join c in db.ConciliacionesBancarias on r.ConciliacionId equals c.Id where c.EmpresaId==empresa && c.CuentaBancariaId==bancoId && c.Id!=id select r.DetalleAsientoId).ToListAsync(ct)).ToHashSet();
        return (await Libro(empresa,b.CuentaContableId,hasta,ct)).Where(x=>!reservadas.Contains(x.Id) && x.Importe!=0).ToArray();
    }

    public static object Calcular(ConciliacionRequest p,IReadOnlyList<LineaLibro> libro,IReadOnlySet<Guid> anteriores,bool tieneAnterior=false)
    {
        if(p.Desde==default || p.Hasta<p.Desde || p.Hasta>Hoy || p.Documento.Movimientos.Length>1000 || p.Documento.Coincidencias.Length>1000) throw new ArgumentException("Revisa fechas y límite de 1,000 filas/grupos.");
        Decimal(p.SaldoInicial);Decimal(p.SaldoFinal);
        var filas=p.Documento.Movimientos;var consultables=libro.Where(x=>!anteriores.Contains(x.Id) && x.Importe!=0).ToDictionary(x=>x.Id);
        var iniciales=new HashSet<Guid>();decimal saldoInicial=0;
        foreach(var id in p.Documento.LibroSaldoInicial) {
            if(tieneAnterior || !consultables.TryGetValue(id,out var l) || l.Fecha>=p.Desde || !iniciales.Add(id)) throw new InvalidOperationException("El saldo inicial solo reconoce líneas anteriores al primer extracto, sin duplicados.");
            saldoInicial+=l.Importe;
        }
        if(!tieneAnterior && saldoInicial!=p.SaldoInicial) throw new InvalidOperationException("Identifica las líneas ya conciliadas que sustentan el saldo inicial bancario. Los demás movimientos anteriores permanecen pendientes.");
        var disponibles=consultables.Where(x=>!iniciales.Contains(x.Key)).ToDictionary(x=>x.Key,x=>x.Value);
        var banco=new Dictionary<Guid,MovimientoExtractoRequest>();
        foreach(var m in filas) {
            Decimal(m.Importe);if(m.Id==Guid.Empty || m.Fecha<p.Desde || m.Fecha>p.Hasta || m.Importe==0 || m.Referencia.Length>100 || m.Concepto.Length is 0 or >300 || !banco.TryAdd(m.Id,m)) throw new ArgumentException("Movimiento bancario inválido, duplicado o fuera del rango.");
        }
        var usadosBanco=new HashSet<Guid>();var usadosLibro=new HashSet<Guid>();
        foreach(var g in p.Documento.Coincidencias) {
            if(g.Banco.Length==0 || g.Libro.Length==0) throw new ArgumentException("Selecciona movimientos en ambos lados.");
            decimal sb=0,sl=0;
            foreach(var id in g.Banco) { if(!banco.TryGetValue(id,out var m) || !usadosBanco.Add(id)) throw new InvalidOperationException("Movimiento del banco inexistente o conciliado más de una vez.");sb+=m.Importe; }
            foreach(var id in g.Libro) { if(!disponibles.TryGetValue(id,out var l) || !usadosLibro.Add(id)) throw new InvalidOperationException("Línea contable inexistente, anulada o ya conciliada.");sl+=l.Importe; }
            if(sb!=sl || sb==0) throw new InvalidOperationException("La agrupación debe sumar el mismo importe distinto de cero en banco y libro.");
            if(g.Banco.Any(id=>Math.Sign(banco[id].Importe)!=Math.Sign(sb)) || g.Libro.Any(id=>Math.Sign(disponibles[id].Importe)!=Math.Sign(sl))) throw new InvalidOperationException("No se compensan entradas y salidas dentro de una coincidencia.");
        }
        var pendientesLibro=disponibles.Values.Where(x=>!usadosLibro.Contains(x.Id)).ToArray();
        if(p.Documento.MotivosPendientes.Count>10000 || p.Documento.MotivosPendientes.Any(x=>!disponibles.ContainsKey(x.Key) || x.Value.Length>300)) throw new ArgumentException("Motivos de pendientes inválidos.");
        var movimientosBanco=filas.Sum(x=>x.Importe);var saldoLibro=libro.Sum(x=>x.Importe);var saldoAjustado=p.SaldoFinal+pendientesLibro.Sum(x=>x.Importe);
        var pendientesBanco=filas.Where(x=>!usadosBanco.Contains(x.Id)).ToArray();
        var diferenciaExtracto=p.SaldoInicial+movimientosBanco-p.SaldoFinal;
        var diferencia=saldoLibro-saldoAjustado;
        var sinMotivo=pendientesLibro.Count(x=>!p.Documento.MotivosPendientes.TryGetValue(x.Id,out var motivo) || string.IsNullOrWhiteSpace(motivo));
        return new{saldoLibro,saldoInicialLibro=libro.Where(x=>x.Fecha<p.Desde).Sum(x=>x.Importe),saldoBanco=p.SaldoFinal,saldoAjustado,diferencia,diferenciaExtracto,pendientesBanco,pendientesLibro,sinMotivo,libro=consultables.Values,puedeCerrar=diferencia==0 && diferenciaExtracto==0 && pendientesBanco.Length==0 && sinMotivo==0};
    }
    async Task<(List<LineaLibro> Libro,HashSet<Guid> Anteriores,string Dependencias,bool TieneAnterior)> Contexto(Guid empresa,CuentaBancaria banco,ConciliacionRequest p,CancellationToken ct)
    {
        var previas=await db.ConciliacionesBancarias.AsNoTracking().Where(x=>x.CuentaBancariaId==banco.Id && x.Id!=p.Id && !x.Descartada).OrderBy(x=>x.Desde).ToListAsync(ct);
        if(previas.Any(x=>!x.Cerrada || x.Hasta>=p.Desde)) throw new InvalidOperationException("Hay un borrador, rango solapado o conciliación posterior. Trabaja en orden cronológico.");
        foreach(var c in previas) if(p.Accion is not ("Reabrir" or "Descartar") && Huella(await Libro(empresa,banco.CuentaContableId,c.Hasta,ct))!=c.HuellaLibroCierre) throw new InvalidOperationException("Una conciliación anterior tiene cambios en el libro. Reabre y descarta los cortes posteriores en orden inverso; después corrige el cierre anterior.");
        var anterior=previas.LastOrDefault();
        if(anterior!=null && (p.Desde!=anterior.Hasta.AddDays(1) || p.SaldoInicial!=anterior.SaldoFinal)) throw new InvalidOperationException("El extracto debe continuar desde el día siguiente y con el saldo final bancario anterior.");
        var ids=previas.Select(x=>x.Id).ToArray();
        var reservados=(await db.ReservasConciliacion.Where(x=>x.EmpresaId==empresa && ids.Contains(x.ConciliacionId)).Select(x=>x.DetalleAsientoId).ToListAsync(ct)).ToHashSet();
        return(await Libro(empresa,banco.CuentaContableId,p.Hasta,ct),reservados,Huella(previas.Select(x=>new{x.Id,x.Version,x.HuellaLibroCierre})),previas.Count>0);
    }
    public async Task<object> Ejecutar(Guid empresa,Guid usuario,ConciliacionRequest p,bool confirmar,CancellationToken ct)
    {
        if(p.SolicitudId==Guid.Empty || p.Accion is not ("Guardar" or "Cerrar" or "Reabrir" or "Descartar") || p.Motivo.Length>300) throw new ArgumentException("Acción, solicitud o motivo inválidos.");
        var hash=Huella(new{empresa,usuario,p.SolicitudId,p.Id,p.CuentaBancariaId,p.VersionEsperada,p.Accion,p.Motivo,p.Desde,p.Hasta,p.SaldoInicial,p.SaldoFinal,p.Documento});
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct);await Bloquear(empresa,ct);var actor=await Actor(empresa,usuario,ct);
        var evento=await db.EventosConciliacion.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa && x.SolicitudId==p.SolicitudId,ct);
        if(evento!=null) { if(evento.HuellaSolicitud!=hash) throw new InvalidOperationException("Solicitud reutilizada con otros datos.");return JsonSerializer.Deserialize<JsonElement>(evento.ResultadoJson,Json); }
        var banco=await db.CuentasBancarias.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa && x.Id==p.CuentaBancariaId,ct) ?? throw new InvalidOperationException("Banco de otra empresa o inexistente.");
        if(!await db.CuentasContables.AnyAsync(x=>x.Id==banco.CuentaContableId && x.EmpresaId==empresa && x.Activa && !db.CuentasContables.Any(h=>h.CuentaPadreId==x.Id),ct)) throw new InvalidOperationException("La cuenta contable no está activa o dejó de ser de movimiento.");
        var c=p.Id.HasValue ? await db.ConciliacionesBancarias.SingleOrDefaultAsync(x=>x.Id==p.Id && x.EmpresaId==empresa,ct) ?? throw new InvalidOperationException("Conciliación inexistente.") : null;
        if(c?.Descartada==true) throw new InvalidOperationException("Un borrador descartado conserva su auditoría y no se edita.");
        if(c!=null && (c.Version!=p.VersionEsperada || c.CuentaBancariaId!=banco.Id || p.Accion!="Guardar" && (c.Desde!=p.Desde || c.Hasta!=p.Hasta))) throw new InvalidOperationException("Versión, banco o fechas no corresponden al borrador.");
        if(c==null && (p.VersionEsperada!=0 || p.Accion!="Guardar")) throw new InvalidOperationException("Primero guarda el borrador.");
        if(c?.Cerrada==true && p.Accion!="Reabrir" || p.Accion=="Reabrir" && c?.Cerrada!=true) throw new InvalidOperationException("La acción no corresponde al estado de la conciliación.");
        if(p.Accion!="Guardar" && (c!.DocumentoJson!=Serializar(p.Documento) || c.SaldoInicial!=p.SaldoInicial || c.SaldoFinal!=p.SaldoFinal)) throw new InvalidOperationException("Guarda los cambios del borrador antes de cerrar o reabrir.");
        if(p.Accion is "Reabrir" or "Descartar" && string.IsNullOrWhiteSpace(p.Motivo)) throw new ArgumentException("La reapertura o descarte requiere motivo.");
        var contexto=await Contexto(empresa,banco,p,ct);
        var reporte=p.Accion is "Reabrir" or "Descartar" ? (object)(c!.ReporteCierreJson==null ? new {saldoLibro=contexto.Libro.Sum(x=>x.Importe),saldoBanco=c.SaldoFinal,saldoAjustado=c.SaldoFinal,diferencia=0m,diferenciaExtracto=0m,pendientesBanco=Array.Empty<object>(),pendientesLibro=Array.Empty<object>()} : JsonSerializer.Deserialize<JsonElement>(c.ReporteCierreJson,Json)) : Calcular(p,contexto.Libro,contexto.Anteriores,contexto.TieneAnterior);
        if(p.Accion=="Cerrar" && !JsonSerializer.SerializeToElement(reporte,Json).GetProperty("puedeCerrar").GetBoolean()) throw new InvalidOperationException("Revisa diferencia, saldo del extracto, movimientos bancarios pendientes y motivos antes de cerrar.");
        var h=Huella(new{hash,libro=contexto.Libro,contexto.Dependencias,version=c?.Version??0});Confirmacion(confirmar,p.HuellaEsperada,h);
        if(!confirmar) return new{huella=h,reporte,accion=p.Accion};
        if(c==null) { c=new ConciliacionBancaria{EmpresaId=empresa,CuentaBancariaId=banco.Id,Desde=p.Desde,Hasta=p.Hasta,DocumentoJson="{}",Usuario=actor};db.ConciliacionesBancarias.Add(c); }
        c.Desde=p.Desde;c.Hasta=p.Hasta;
        c.Version++;c.DocumentoJson=Serializar(p.Documento);c.SaldoInicial=p.SaldoInicial;c.SaldoFinal=p.SaldoFinal;
        c.Cerrada=p.Accion=="Cerrar";c.Usuario=actor;
        c.Descartada=p.Accion=="Descartar";
        if(c.Cerrada){c.HuellaLibroCierre=Huella(contexto.Libro);c.ReporteCierreJson=Serializar(reporte);}
        var actuales=await db.ReservasConciliacion.Where(x=>x.ConciliacionId==c.Id).ToListAsync(ct);var nuevas=p.Documento.Coincidencias.SelectMany(x=>x.Libro).Concat(p.Documento.LibroSaldoInicial).ToHashSet();
        if(c.Descartada) nuevas.Clear();
        db.ReservasConciliacion.RemoveRange(actuales.Where(x=>!nuevas.Contains(x.DetalleAsientoId)));
        foreach(var id in nuevas.Except(actuales.Select(x=>x.DetalleAsientoId))) db.ReservasConciliacion.Add(new(){EmpresaId=empresa,ConciliacionId=c.Id,DetalleAsientoId=id});
        var resultado=new{registrado=true,id=c.Id,version=c.Version,cerrada=c.Cerrada,descartada=c.Descartada};
        db.EventosConciliacion.Add(new(){EmpresaId=empresa,ConciliacionId=c.Id,SolicitudId=p.SolicitudId,Version=c.Version,Accion=p.Accion,Motivo=p.Motivo,Usuario=actor,HuellaSolicitud=hash,DocumentoJson=Serializar(p),ResultadoJson=Serializar(resultado)});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return resultado;
    }
    public async Task<object> Historial(Guid empresa,int pagina,CancellationToken ct)
    {
        if(pagina<1 || pagina>100000) throw new ArgumentException("Página inválida.");
        var q=from c in db.ConciliacionesBancarias.AsNoTracking() join b in db.CuentasBancarias on c.CuentaBancariaId equals b.Id where c.EmpresaId==empresa select new{c.Id,c.Desde,c.Hasta,c.SaldoFinal,c.Version,c.Cerrada,c.Descartada,banco=b.Alias};
        return new{total=await q.CountAsync(ct),items=await q.OrderByDescending(x=>x.Hasta).ThenBy(x=>x.Id).Skip((pagina-1)*50).Take(50).ToListAsync(ct)};
    }
    public async Task<object> Detalle(Guid empresa,Guid id,CancellationToken ct)
    {
        var c=await db.ConciliacionesBancarias.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa && x.Id==id,ct) ?? throw new InvalidOperationException("Conciliación inexistente.");
        var b=await db.CuentasBancarias.AsNoTracking().SingleAsync(x=>x.Id==c.CuentaBancariaId && x.EmpresaId==empresa,ct);
        var libro=await Libro(empresa,b.CuentaContableId,c.Hasta,ct);
        var previas=await db.ConciliacionesBancarias.Where(x=>x.CuentaBancariaId==b.Id && x.Hasta<c.Desde && x.Cerrada && !x.Descartada).Select(x=>x.Id).ToListAsync(ct);
        var reservados=(await db.ReservasConciliacion.Where(x=>previas.Contains(x.ConciliacionId)).Select(x=>x.DetalleAsientoId).ToListAsync(ct)).ToHashSet();
        var p=new ConciliacionRequest{Id=c.Id,CuentaBancariaId=b.Id,Desde=c.Desde,Hasta=c.Hasta,SaldoInicial=c.SaldoInicial,SaldoFinal=c.SaldoFinal,Documento=Documento(c.DocumentoJson)};
        object? reporte=null;string? advertencia=null;
        try{reporte=Calcular(p,libro,reservados,previas.Count>0);}catch(InvalidOperationException e){advertencia=e.Message;}
        return new{c.Id,c.CuentaBancariaId,c.Desde,c.Hasta,c.SaldoInicial,c.SaldoFinal,c.Version,c.Cerrada,c.Descartada,documento=p.Documento,reporte,libro,advertencia,libroSinCambios=!c.Cerrada || c.HuellaLibroCierre==Huella(libro),reporteCierre=c.ReporteCierreJson==null?(JsonElement?)null:JsonSerializer.Deserialize<JsonElement>(c.ReporteCierreJson,Json),eventos=await db.EventosConciliacion.Where(x=>x.ConciliacionId==id).OrderBy(x=>x.Version).Select(x=>new{x.Version,x.Accion,x.Motivo,x.Usuario,x.CreatedAtUtc}).ToListAsync(ct)};
    }
}
