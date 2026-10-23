using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Inventario;

namespace SistemaContable.Api.Services.Contabilidad;

public sealed record OperacionActivoContableRequest(
    Guid SolicitudId, Guid Version, DateOnly Fecha, string Motivo,
    Guid BodegaId=default, DateOnly InicioDepreciacion=default, int VidaMeses=0,
    decimal Residual=0, Guid CuentaActivoId=default, Guid CuentaAcumuladaId=default,
    Guid CuentaGastoId=default, Guid CuentaGananciaId=default, Guid CuentaPerdidaId=default,
    decimal Recuperacion=0, Guid CuentaRecuperacionId=default, string? Revision=null);
public sealed record LineaActivo(Guid CuentaId,string Cuenta,decimal Debe,decimal Haber);
public sealed record PlanActivo(string Tipo,DateOnly Fecha,string Equipo,decimal Costo,
    decimal Acumulada,decimal ValorLibros,decimal Depreciacion,decimal Recuperacion,
    decimal Resultado,decimal ValorInventario,Guid Version,List<LineaActivo> Lineas);
internal sealed record RevisionActivo(Guid Empresa,Guid Usuario,Guid Activo,string Tipo,
    string Huella,string Plan,DateTimeOffset Vence);

public sealed class ActivosContablesService(ApplicationDbContext db,
    MovimientosInventarioService movimientos,IDataProtectionProvider protection)
{
    private readonly IDataProtector protector=protection.CreateProtector("ActivosContables.Revision.v1");
    public static DateOnly Hoy=>DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));
    static DateOnly Mes(DateOnly d)=>new(d.Year,d.Month,1);
    static DateOnly Fin(DateOnly d)=>Mes(d).AddMonths(1).AddDays(-1);
    static decimal R(decimal n)=>decimal.Round(n,2,MidpointRounding.AwayFromZero);
    static int Diferencia(DateOnly a,DateOnly b)=>(b.Year-a.Year)*12+b.Month-a.Month;
    static string Hash(object x)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(x))));
    static void Dinero(decimal n,string nombre){if(n<0||n>99999999999999.99m||R(n)!=n)throw new ArgumentException(nombre+" debe ser positivo o cero y tener máximo dos decimales.");}
    async Task Bloquear(Guid empresa,CancellationToken ct){
        // Same ordering as inventory operations; serializes numbering and asset state.
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={"inventario-movimientos-"+empresa},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; IF @r<0 THROW 51000,'Inventario ocupado',1;",ct);
    }
    public async Task<object> Opciones(Guid empresa,CancellationToken ct){
        var cuentas=await db.CuentasContables.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activa&&!db.CuentasContables.Any(c=>c.CuentaPadreId==x.Id)).OrderBy(x=>x.Codigo).Select(x=>new{x.Id,x.Codigo,x.Nombre,x.Tipo}).ToListAsync(ct);
        var bodegas=await db.Bodegas.AsNoTracking().Where(x=>x.EmpresaId==empresa&&x.Activo).OrderBy(x=>x.Nombre).Select(x=>new{x.Id,x.Codigo,x.Nombre}).ToListAsync(ct);
        return new{fecha=Hoy,cuentas,bodegas,integracionActiva=await db.IntegracionesInventario.AnyAsync(x=>x.EmpresaId==empresa,ct)};
    }
    public async Task<object> Detalle(Guid empresa,Guid id,CancellationToken ct){
        if(!await db.ActivosFijos.AnyAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct))throw new ArgumentException("Equipo inexistente.");
        var c=await db.ContabilidadesActivos.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ActivoId==id,ct);
        var historial=await (from o in db.OperacionesContablesActivos.AsNoTracking() join a in db.AsientosContables on o.AsientoId equals a.Id where o.EmpresaId==empresa&&o.ActivoId==id orderby o.Fecha descending,o.CreatedAtUtc descending select new{o.Id,o.Tipo,o.Fecha,o.Importe,o.Motivo,o.Usuario,o.AsientoId,o.ResultadoJson,numeroAsiento=a.Numero}).ToListAsync(ct);
        return new{configuracion=c,proximoMes=c==null?null:(DateOnly?)(c.UltimoMes?.AddMonths(1)??c.InicioDepreciacion),valorLibros=c==null||c.Baja?0:c.Costo-c.Acumulada,historial};
    }
    public async Task<object> Ejecutar(Guid empresa,Guid usuario,Guid id,string tipo,OperacionActivoContableRequest p,bool revisar,CancellationToken ct){
        if(tipo is not ("capitalizar" or "depreciar" or "baja"))throw new ArgumentException("Operación inválida.");
        if(p.SolicitudId==Guid.Empty||p.Version==Guid.Empty||p.Motivo?.Trim().Length is not (>=1 and <=500))throw new ArgumentException("Indica un motivo de hasta 500 caracteres y actualiza el equipo.");
        var huella=Hash(new{empresa,usuario,id,tipo,p=p with{Revision=null}});
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable,ct); await Bloquear(empresa,ct);
        if(!await db.Empresas.AnyAsync(x=>x.Id==empresa&&x.Activa,ct))throw new InvalidOperationException("Empresa inactiva.");
        var actor=await db.Usuarios.Where(x=>x.Id==usuario&&x.Activo).Select(x=>x.NombreUsuario).SingleAsync(ct);
        var anterior=await db.OperacionesContablesActivos.AsNoTracking().SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.SolicitudId==p.SolicitudId,ct);
        if(anterior!=null){if(anterior.Huella!=huella)throw new InvalidOperationException("Esta solicitud se usó con otros datos.");await tx.CommitAsync(ct);return JsonSerializer.Deserialize<JsonElement>(anterior.ResultadoJson);}
        var a=await db.ActivosFijos.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id,ct)??throw new ArgumentException("Equipo inexistente.");
        var c=await db.ContabilidadesActivos.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ActivoId==id,ct);
        if((c?.Version??a.Version)!=p.Version)throw new InvalidOperationException("El equipo o su contabilidad cambiaron. Actualiza y revisa nuevamente.");
        if(a.Baja||c?.Baja==true)throw new InvalidOperationException("El equipo está dado de baja; conserva su historial y no admite más depreciación.");
        if(p.Fecha.Year<1900||p.Fecha>Hoy||p.Fecha<a.FechaAdquisicion)throw new ArgumentException("La fecha debe estar entre la adquisición y hoy.");
        var plan=await Preparar(empresa,a,c,tipo,p,ct);
        var planHash=Hash(plan);
        if(revisar){var token=protector.Protect(JsonSerializer.Serialize(new RevisionActivo(empresa,usuario,id,tipo,huella,planHash,DateTimeOffset.UtcNow.AddMinutes(20))));await tx.CommitAsync(ct);return new{plan,revision=token};}
        RevisionActivo? validada=null;
        try{validada=JsonSerializer.Deserialize<RevisionActivo>(protector.Unprotect(p.Revision??""));}catch(Exception e)when(e is CryptographicException or JsonException or ArgumentException){throw new InvalidOperationException("Revisa la operación antes de confirmar.");}
        if(validada==null||validada.Empresa!=empresa||validada.Usuario!=usuario||validada.Activo!=id||validada.Tipo!=tipo||validada.Huella!=huella||validada.Plan!=planHash||validada.Vence<DateTimeOffset.UtcNow)throw new InvalidOperationException("La revisión cambió o venció. Revisa nuevamente antes de confirmar.");
        Guid? movimientoId=null;
        if(tipo=="capitalizar"){
            var m=await movimientos.RegistrarEnTransaccionAsync(empresa,usuario,new MovimientoInventarioRequest{SolicitudId=p.SolicitudId,Tipo="Salida",ArticuloId=a.ArticuloId,BodegaOrigenId=p.BodegaId,Cantidad=1,Motivo="Capitalización de activo fijo · "+a.Codigo,Referencia=a.Codigo},ct,contabilizar:false);
            movimientoId=m.Id;
            var integracion=await db.IntegracionesInventario.SingleAsync(x=>x.EmpresaId==empresa,ct);
            integracion.ValorBase-=plan.ValorInventario;
            c=new ContabilidadActivo{EmpresaId=empresa,ActivoId=id,BodegaId=p.BodegaId,FechaCapitalizacion=p.Fecha,InicioDepreciacion=p.InicioDepreciacion,VidaMeses=p.VidaMeses,Costo=plan.Costo,Residual=p.Residual,CuentaActivoId=p.CuentaActivoId,CuentaAcumuladaId=p.CuentaAcumuladaId,CuentaGastoId=p.CuentaGastoId,CuentaGananciaId=p.CuentaGananciaId,CuentaPerdidaId=p.CuentaPerdidaId};db.ContabilidadesActivos.Add(c);
        }else if(tipo=="depreciar"){c!.Acumulada=plan.Acumulada;c.UltimoMes=Mes(p.Fecha);c.Version=Guid.NewGuid();c.UpdatedAtUtc=DateTimeOffset.UtcNow;}
        else {c!.Acumulada=plan.Acumulada;c.Baja=true;c.FechaBaja=p.Fecha;c.Version=Guid.NewGuid();c.UpdatedAtUtc=DateTimeOffset.UtcNow;a.Baja=true;}
        var numero=(await db.AsientosContables.Where(x=>x.EmpresaId==empresa).MaxAsync(x=>(int?)x.Numero,ct)??0)+1;
        var periodos=await db.PeriodosContables.Where(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.Fecha&&x.FechaFin>=p.Fecha).ToListAsync(ct);
        var asiento=await new AsientoContableService(db).CrearDocumentoInventarioAsync(empresa,new AsientoContableCrearDto{PeriodoContableId=periodos.Single().Id,Fecha=p.Fecha,Numero=numero,Concepto=$"{plan.Tipo} · {a.Codigo} · {a.Nombre}",TipoDocumento="Activo fijo",DocumentoReferencia=a.Codigo,CreatedBy=actor,Detalles=plan.Lineas.Select(l=>new DetalleAsientoCrearDto{CuentaContableId=l.CuentaId,Debe=l.Debe,Haber=l.Haber}).ToList()},ct);
        if(tipo=="capitalizar")db.AsientosInventario.Add(new(){EmpresaId=empresa,Origen="CapitalizacionActivo",DocumentoId=c!.Id,AsientoId=asiento.Id,VariacionValor=-plan.ValorInventario,ImporteContable=-plan.Costo,ValorBaseFinal=(await db.IntegracionesInventario.SingleAsync(x=>x.EmpresaId==empresa,ct)).ValorBase});
        a.Version=Guid.NewGuid();a.UpdatedAtUtc=DateTimeOffset.UtcNow;
        var evento=await db.EventosActivosFijos.Where(x=>x.ActivoId==id).MaxAsync(x=>(long?)x.Numero,ct)??0;
        db.EventosActivosFijos.Add(new(){EmpresaId=empresa,ActivoId=id,Numero=evento+1,Tipo=tipo=="capitalizar"?"Capitalizacion":tipo=="depreciar"?"Depreciacion":"BajaContable",Fecha=p.Fecha,Ubicacion=a.Ubicacion,Motivo=p.Motivo.Trim(),Usuario=actor});
        var resultado=new{plan,asientoId=asiento.Id,numeroAsiento=asiento.Numero,version=c!.Version};
        db.OperacionesContablesActivos.Add(new(){EmpresaId=empresa,ActivoId=id,SolicitudId=p.SolicitudId,Tipo=tipo=="capitalizar"?"Capitalizacion":tipo=="depreciar"?"Depreciacion":"Baja",Fecha=p.Fecha,AsientoId=asiento.Id,MovimientoId=movimientoId,Importe=tipo=="depreciar"?plan.Depreciacion:tipo=="capitalizar"?plan.Costo:plan.ValorLibros,Motivo=p.Motivo.Trim(),Usuario=actor,Huella=huella,ResultadoJson=JsonSerializer.Serialize(resultado,new JsonSerializerOptions(JsonSerializerDefaults.Web))});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return resultado;
    }
    async Task<CuentaContable> Cuenta(Guid empresa,Guid id,TipoCuenta tipo,CancellationToken ct){
        var c=await db.CuentasContables.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.Id==id&&x.Activa&&x.Tipo==tipo,ct);
        if(c==null||await db.CuentasContables.AnyAsync(x=>x.CuentaPadreId==id,ct))throw new InvalidOperationException("Selecciona cuentas activas de movimiento de esta empresa y del tipo correspondiente.");return c;
    }
    async Task<PlanActivo> Preparar(Guid empresa,ControlActivoFijo a,ContabilidadActivo? c,string tipo,OperacionActivoContableRequest p,CancellationToken ct){
        if(await db.PeriodosContables.CountAsync(x=>x.EmpresaId==empresa&&!x.Cerrado&&x.FechaInicio<=p.Fecha&&x.FechaFin>=p.Fecha,ct)!=1)throw new InvalidOperationException("Debe existir un único período contable abierto para la fecha seleccionada.");
        var lines=new List<LineaActivo>();
        async Task Linea(Guid id,TipoCuenta t,decimal debe,decimal haber){var cu=await Cuenta(empresa,id,t,ct);if(debe!=0||haber!=0)lines.Add(new(id,cu.Codigo+" · "+cu.Nombre,debe,haber));}
        decimal costo,acumulada,dep=0,recuperacion=0,resultado=0,valor=0;
        if(tipo=="capitalizar"){
            if(c!=null)throw new InvalidOperationException("El equipo ya está capitalizado.");
            if(p.VidaMeses is <1 or >1200||p.InicioDepreciacion.Year<1900||p.InicioDepreciacion.Day!=1||p.InicioDepreciacion<Mes(p.Fecha)||p.InicioDepreciacion>Mes(Hoy).AddMonths(12))throw new ArgumentException("Define vida útil de 1 a 1200 meses y un inicio en el primer día de un mes, desde el mes de capitalización.");
            var integracion=await db.IntegracionesInventario.SingleOrDefaultAsync(x=>x.EmpresaId==empresa,ct)??throw new InvalidOperationException("Activa y concilia la integración contable de inventario antes de capitalizar.");
            if(p.Fecha<integracion.FechaInicio)throw new InvalidOperationException("La capitalización no puede ser anterior al inicio de la integración de inventario.");
            var d=await DisponibilidadActivos.Consultar(db,empresa,a.ArticuloId,ct);if(d.Mensaje!="")throw new InvalidOperationException(d.Mensaje);
            if(d.Existencias<d.Registrados)throw new InvalidOperationException("Faltan unidades para los equipos pendientes de capitalización.");
            var stock=await db.ExistenciasInventario.SingleOrDefaultAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==a.ArticuloId&&x.BodegaId==p.BodegaId,ct);
            if(stock==null||stock.Cantidad<1||!await db.Bodegas.AnyAsync(x=>x.Id==p.BodegaId&&x.EmpresaId==empresa&&x.Activo,ct))throw new InvalidOperationException("Selecciona una bodega activa con una unidad disponible.");
            await ReservasVenta.Validar(db,empresa,p.BodegaId,[(a.ArticuloId,1m)],ct);
            var v=await db.ValoracionesInventario.SingleAsync(x=>x.EmpresaId==empresa&&x.ArticuloId==a.ArticuloId,ct);
            valor=v.CantidadValorada==1?v.ValorTotal:decimal.Round(v.ValorTotal/v.CantidadValorada,4,MidpointRounding.AwayFromZero);
            if(integracion.ValorBase<valor)throw new InvalidOperationException("El saldo contable del inventario no permite esta capitalización. Revisa la integración.");
            costo=R(integracion.ValorBase)-R(integracion.ValorBase-valor);acumulada=0;
            Dinero(p.Residual,"Valor residual");if(costo<=0||p.Residual>=costo)throw new ArgumentException("El costo debe ser mayor que cero y el valor residual menor que el costo.");
            if((costo-p.Residual)/p.VidaMeses<0.01m)throw new ArgumentException("El importe mensual debe ser al menos GTQ 0.01. Revisa la vida útil y el residual.");
            var ids=new[]{p.CuentaActivoId,p.CuentaAcumuladaId,p.CuentaGastoId,p.CuentaGananciaId,p.CuentaPerdidaId,integracion.InventarioId};if(ids.Distinct().Count()!=6)throw new ArgumentException("Las cuentas del activo, depreciación, resultados e inventario deben ser diferentes.");
            await Cuenta(empresa,p.CuentaAcumuladaId,TipoCuenta.Activo,ct);await Cuenta(empresa,p.CuentaGastoId,TipoCuenta.Gasto,ct);await Cuenta(empresa,p.CuentaGananciaId,TipoCuenta.Ingreso,ct);await Cuenta(empresa,p.CuentaPerdidaId,TipoCuenta.Gasto,ct);
            await Linea(p.CuentaActivoId,TipoCuenta.Activo,costo,0);await Linea(integracion.InventarioId,TipoCuenta.Activo,0,costo);
        }else{
            if(c==null)throw new InvalidOperationException("Configura y capitaliza el activo antes de depreciar o registrar una baja contable.");
            if(p.Fecha<c.FechaCapitalizacion)throw new ArgumentException("La fecha no puede ser anterior a la capitalización.");
            costo=c.Costo;acumulada=c.Acumulada;
            var siguiente=c.UltimoMes?.AddMonths(1)??c.InicioDepreciacion;
            if(tipo=="depreciar"){
                if(Mes(p.Fecha)!=siguiente||p.Fecha!=Fin(p.Fecha))throw new InvalidOperationException("Registra el siguiente mes pendiente, con fecha al cierre del mes. No se permiten duplicados ni saltos.");
                var n=Diferencia(c.InicioDepreciacion,siguiente)+1;if(n>c.VidaMeses)throw new InvalidOperationException("La vida útil ya fue depreciada completamente.");
                dep=R((c.Costo-c.Residual)*n/c.VidaMeses)-c.Acumulada;
                if(dep<=0)throw new InvalidOperationException("El cargo del mes resulta cero. Revisa costo y vida útil antes de capitalizar.");
                acumulada+=dep;await Linea(c.CuentaGastoId,TipoCuenta.Gasto,dep,0);await Linea(c.CuentaAcumuladaId,TipoCuenta.Activo,0,dep);
            }else{
                if(a.EmpleadoId!=null)throw new InvalidOperationException("Registra primero la devolución del equipo asignado.");
                var ultimaCustodia=await db.EventosActivosFijos.Where(x=>x.ActivoId==a.Id&&x.Tipo!="Depreciacion").MaxAsync(x=>(DateOnly?)x.Fecha,ct);
                if(p.Fecha<ultimaCustodia||c.UltimoMes!=null&&p.Fecha<Fin(c.UltimoMes.Value))throw new ArgumentException("La baja debe ser posterior a la última operación y depreciación.");
                var meses=Math.Clamp(Diferencia(c.InicioDepreciacion,Mes(p.Fecha)),0,c.VidaMeses);
                var registrados=c.UltimoMes==null?0:Diferencia(c.InicioDepreciacion,c.UltimoMes.Value)+1;
                if(registrados<meses)throw new InvalidOperationException("Registra primero los meses completos de depreciación pendientes antes de la baja.");
                if(p.Fecha>=c.InicioDepreciacion&&meses<c.VidaMeses){var fraccion=(decimal)p.Fecha.Day/DateTime.DaysInMonth(p.Fecha.Year,p.Fecha.Month);var objetivo=R((c.Costo-c.Residual)*(meses+fraccion)/c.VidaMeses);dep=Math.Max(0,objetivo-c.Acumulada);acumulada+=dep;}
                Dinero(p.Recuperacion,"Recuperación");recuperacion=p.Recuperacion;resultado=recuperacion-(costo-acumulada);
                if(recuperacion>0){if(await db.IntegracionesInventario.AnyAsync(x=>x.EmpresaId==empresa&&x.InventarioId==p.CuentaRecuperacionId,ct))throw new ArgumentException("La recuperación no puede registrarse en la cuenta de inventario.");if(new[]{c.CuentaActivoId,c.CuentaAcumuladaId}.Contains(p.CuentaRecuperacionId))throw new ArgumentException("La cuenta de recuperación debe ser diferente del activo y su depreciación.");await Linea(p.CuentaRecuperacionId,TipoCuenta.Activo,recuperacion,0);}
                await Linea(c.CuentaGastoId,TipoCuenta.Gasto,dep,0);
                await Linea(c.CuentaAcumuladaId,TipoCuenta.Activo,acumulada-dep,0);
                if(resultado<0)await Linea(c.CuentaPerdidaId,TipoCuenta.Gasto,-resultado,0);else if(resultado>0)await Linea(c.CuentaGananciaId,TipoCuenta.Ingreso,0,resultado);
                await Linea(c.CuentaActivoId,TipoCuenta.Activo,0,costo);
            }
        }
        if(lines.Sum(x=>x.Debe)!=lines.Sum(x=>x.Haber))throw new InvalidOperationException("El asiento de activo no está cuadrado.");
        return new(tipo=="capitalizar"?"Capitalización":tipo=="depreciar"?"Depreciación":"Baja contable",p.Fecha,a.Codigo+" · "+a.Nombre,costo,acumulada,costo-acumulada,dep,recuperacion,resultado,valor,c?.Version??a.Version,lines);
    }
}


