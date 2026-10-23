using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Contabilidad;
using SistemaContable.Api.Services.Seguridad;

var nombre="SistemaContable_ConciliacionesTests_"+Guid.NewGuid().ToString("N");
var servidor=Environment.GetEnvironmentVariable("SISTEMA_TEST_SQL_SERVER")??@"(localdb)\MSSQLLocalDB";
var conexion=new Microsoft.Data.SqlClient.SqlConnectionStringBuilder { DataSource=servidor, InitialCatalog=nombre,IntegratedSecurity=true,TrustServerCertificate=true }.ConnectionString;
var opciones=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(conexion).Options;
await using var db=new ApplicationDbContext(opciones);
var json=new JsonSerializerOptions(JsonSerializerDefaults.Web);var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));var fecha=hoy.AddDays(-3);int checks=0;
JsonElement J(object x)=>JsonSerializer.SerializeToElement(x,json);
void Check(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);Console.WriteLine($"PASS {++checks}: {mensaje}");}
async Task Falla(Func<Task> f,string mensaje){try{await f();throw new Exception("No rechazó: "+mensaje);}catch(Exception e) when(e is InvalidOperationException or ArgumentException){Check(true,mensaje);db.ChangeTracker.Clear();}}
try {
 await db.Database.MigrateAsync();Check(!(await db.Database.GetPendingMigrationsAsync()).Any(),"Migraciones completas en base temporal");
 var empresa=new Empresa{Nombre="Banco prueba"};var otra=new Empresa{Nombre="Otra empresa"};var user=new Usuario{Nombre="Pruebas",NombreUsuario="conciliador",PasswordHash="solo-fixture"};
 var cuenta=new CuentaContable{EmpresaId=empresa.Id,Codigo="1.1.2.1",Nombre="Banco exclusivo GTQ",Tipo=TipoCuenta.Activo};var contrapartida=new CuentaContable{EmpresaId=empresa.Id,Codigo="3.1",Nombre="Capital",Tipo=TipoCuenta.Patrimonio};
 var periodo=new PeriodoContable{EmpresaId=empresa.Id,Anio=hoy.Year,Mes=hoy.Month,FechaInicio=hoy.AddYears(-1),FechaFin=hoy.AddYears(1)};
 db.AddRange(empresa,otra,user,cuenta,contrapartida,periodo);await db.SaveChangesAsync();
 async Task<(Guid A,Guid D)> Asiento(DateOnly dia,decimal importe,int numero) {
  var a=new AsientoContable{EmpresaId=empresa.Id,PeriodoContableId=periodo.Id,Fecha=dia,Numero=numero,Concepto="Movimiento "+numero};
  var d=new DetalleAsiento{AsientoContableId=a.Id,CuentaContableId=cuenta.Id,Linea=1,Debe=Math.Max(importe,0),Haber=Math.Max(-importe,0),DebeOriginal=Math.Max(importe,0),HaberOriginal=Math.Max(-importe,0)};
  db.AddRange(a,d,new DetalleAsiento{AsientoContableId=a.Id,CuentaContableId=contrapartida.Id,Linea=2,Debe=d.Haber,Haber=d.Debe,DebeOriginal=d.Haber,HaberOriginal=d.Debe});await db.SaveChangesAsync();return(a.Id,d.Id);
 }
 var apertura=await Asiento(fecha.AddDays(-1),1000,1);var retiro=await Asiento(fecha,-100,2);var pendiente=await Asiento(fecha,-50,3);
 var cantidadAsientos=await db.AsientosContables.CountAsync();var saldoInicial=await db.DetallesAsiento.Where(x=>x.CuentaContableId==cuenta.Id).SumAsync(x=>x.Debe-x.Haber);
 var s=new ConciliacionesService(db);var bp=new CuentaBancariaRequest{SolicitudId=Guid.NewGuid(),Banco="Banco de prueba",Alias="Principal",CuentaContableId=cuenta.Id};
 var bv=J(await s.Banco(empresa.Id,user.Id,bp,false,default));Check(await db.CuentasBancarias.CountAsync()==0,"Vista previa de banco sin efectos");bp.HuellaEsperada=bv.GetProperty("huella").GetString();
 var banco=J(await s.Banco(empresa.Id,user.Id,bp,true,default)).GetProperty("id").GetGuid();
 Check(J(await s.Banco(empresa.Id,user.Id,bp,true,default)).GetProperty("id").GetGuid()==banco,"Banco idempotente");
 bp.Alias="Otro";await Falla(async()=>{await s.Banco(empresa.Id,user.Id,bp,true,default);},"Rechaza solicitud de banco modificada");bp.Alias="Principal";
 var bp2=new CuentaBancariaRequest{SolicitudId=Guid.NewGuid(),Banco="Otro",Alias="Duplicado",CuentaContableId=cuenta.Id};await Falla(async()=>{await s.Banco(empresa.Id,user.Id,bp2,false,default);},"Una cuenta contable no representa dos bancos");
 await Falla(async()=>{await s.Banco(otra.Id,user.Id,bp2,false,default);},"Banco no usa cuenta de otra empresa");
 var bm=new MovimientoExtractoRequest{Id=Guid.NewGuid(),Fecha=fecha,Concepto="Retiro",Referencia="R1",Importe=-100};
 var p=new ConciliacionRequest{SolicitudId=Guid.NewGuid(),CuentaBancariaId=banco,Desde=fecha,Hasta=fecha,SaldoInicial=1000,SaldoFinal=900,Documento=new(){LibroSaldoInicial=[apertura.D],Movimientos=[bm],Coincidencias=[new(){Banco=[bm.Id],Libro=[retiro.D]}],MotivosPendientes=new(){[pendiente.D]="Cheque sin cobrar"}}};
 var preview=J(await s.Ejecutar(empresa.Id,user.Id,p,false,default));var rep=preview.GetProperty("reporte");
 Check(rep.GetProperty("saldoLibro").GetDecimal()==850,"Libro incluye saldo y pendientes anteriores");Check(rep.GetProperty("saldoAjustado").GetDecimal()==850,"Ajusta banco por cheque pendiente");Check(rep.GetProperty("puedeCerrar").GetBoolean(),"Cierre permite pendiente del libro documentado");
 Check(await db.ConciliacionesBancarias.CountAsync()==0,"Vista previa de conciliación sin efectos");
 p.HuellaEsperada=preview.GetProperty("huella").GetString();var saved=J(await s.Ejecutar(empresa.Id,user.Id,p,true,default));p.Id=saved.GetProperty("id").GetGuid();
 Check(await db.EventosConciliacion.CountAsync()==1 && await db.ReservasConciliacion.CountAsync()==2,"Borrador guarda evento y reservas de apertura/coincidencia");
 // El reintento usa exactamente el cuerpo original, sin añadir el id obtenido.
 var id=p.Id;p.Id=null;Check(J(await s.Ejecutar(empresa.Id,user.Id,p,true,default)).GetProperty("id").GetGuid()==id,"Guardar idempotente sin duplicar eventos");p.Id=id;p.VersionEsperada=1;
 var asientos=new AsientoContableService(db);
 await Falla(async()=>{await asientos.AnularAsync(empresa.Id,retiro.A,new(){MotivoAnulacion="Prueba"});},"Protege anulación de línea vinculada");
 await Falla(async()=>{await asientos.ActualizarAsync(empresa.Id,retiro.A,new());},"Protege edición de línea vinculada");
 p.SolicitudId=Guid.NewGuid();p.Accion="Cerrar";var cierre=J(await s.Ejecutar(empresa.Id,user.Id,p,false,default));p.HuellaEsperada=cierre.GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,p,true,default);p.VersionEsperada=2;
 var detalle=J(await s.Detalle(empresa.Id,id!.Value,default));Check(detalle.GetProperty("cerrada").GetBoolean() && detalle.GetProperty("libroSinCambios").GetBoolean(),"Cierre vigente con instantánea");
 await Falla(async()=>{await s.Detalle(otra.Id,id.Value,default);},"Consulta no cruza empresas");
 p.Accion="Guardar";p.SolicitudId=Guid.NewGuid();await Falla(async()=>{await s.Ejecutar(empresa.Id,user.Id,p,false,default);},"No edita un cierre");
 var pendienteBanco=new MovimientoExtractoRequest{Id=Guid.NewGuid(),Fecha=fecha.AddDays(1),Concepto="Cheque cobrado",Importe=-50};
 var siguiente=new ConciliacionRequest{SolicitudId=Guid.NewGuid(),CuentaBancariaId=banco,Desde=fecha.AddDays(1),Hasta=fecha.AddDays(1),SaldoInicial=900,SaldoFinal=850,Documento=new(){Movimientos=[pendienteBanco],Coincidencias=[new(){Banco=[pendienteBanco.Id],Libro=[pendiente.D]}]}};
 var sig=J(await s.Ejecutar(empresa.Id,user.Id,siguiente,false,default));Check(sig.GetProperty("reporte").GetProperty("puedeCerrar").GetBoolean(),"Arrastra cheque anterior y excluye líneas ya conciliadas");siguiente.HuellaEsperada=sig.GetProperty("huella").GetString();var guardadoSig=J(await s.Ejecutar(empresa.Id,user.Id,siguiente,true,default));siguiente.Id=guardadoSig.GetProperty("id").GetGuid();siguiente.VersionEsperada=1;
 p.Accion="Reabrir";p.Motivo="Corrección autorizada";p.SolicitudId=Guid.NewGuid();await Falla(async()=>{await s.Ejecutar(empresa.Id,user.Id,p,false,default);},"No reabre con conciliación posterior dependiente");
 siguiente.Accion="Cerrar";siguiente.SolicitudId=Guid.NewGuid();var sigc=J(await s.Ejecutar(empresa.Id,user.Id,siguiente,false,default));siguiente.HuellaEsperada=sigc.GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,siguiente,true,default);siguiente.VersionEsperada=2;
 await Asiento(fecha,10,4);Check(!J(await s.Detalle(empresa.Id,id.Value,default)).GetProperty("libroSinCambios").GetBoolean(),"Asiento retroactivo invalida vigencia visible del cierre");
 Check(J(await s.Detalle(empresa.Id,id.Value,default)).GetProperty("reporteCierre").GetProperty("saldoLibro").GetDecimal()==850,"Instantánea original conserva importes previos");
 siguiente.Accion="Reabrir";siguiente.Motivo="Actualizar cierre";siguiente.SolicitudId=Guid.NewGuid();siguiente.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,siguiente,false,default)).GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,siguiente,true,default);siguiente.VersionEsperada=3;
 Check(!J(await s.Detalle(empresa.Id,siguiente.Id!.Value,default)).GetProperty("cerrada").GetBoolean(),"Reabre el último corte aunque el cierre anterior haya cambiado");
 siguiente.Accion="Descartar";siguiente.SolicitudId=Guid.NewGuid();siguiente.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,siguiente,false,default)).GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,siguiente,true,default);
 Check(J(await s.Detalle(empresa.Id,siguiente.Id.Value,default)).GetProperty("descartada").GetBoolean() && !await db.ReservasConciliacion.AnyAsync(x=>x.ConciliacionId==siguiente.Id),"Descarta borrador posterior con auditoría y libera sus reservas");
 p.SolicitudId=Guid.NewGuid();p.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,p,false,default)).GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,p,true,default);
 Check(!J(await s.Detalle(empresa.Id,id.Value,default)).GetProperty("cerrada").GetBoolean(),"Permite corregir cierre anterior tras retirar el posterior");
 // Una cuenta independiente permite probar reapertura y revisión de huella sin dependencias.
 var cuenta2=new CuentaContable{EmpresaId=empresa.Id,Codigo="1.1.2.1.1",Nombre="Cuenta fixture segunda",Tipo=TipoCuenta.Activo};
 // No convertir el banco original en agrupadora: la fixture usa una raíz distinta de movimiento.
 cuenta2.Codigo="1.1.2.1.9";db.CuentasContables.Add(cuenta2);await db.SaveChangesAsync();
 var b2=new CuentaBancariaRequest{SolicitudId=Guid.NewGuid(),Banco="Segundo",Alias="Segundo",CuentaContableId=cuenta2.Id};b2.HuellaEsperada=J(await s.Banco(empresa.Id,user.Id,b2,false,default)).GetProperty("huella").GetString();var bank2=J(await s.Banco(empresa.Id,user.Id,b2,true,default)).GetProperty("id").GetGuid();
 var empty=new ConciliacionRequest{SolicitudId=Guid.NewGuid(),CuentaBancariaId=bank2,Desde=fecha,Hasta=fecha,Documento=new()};empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();var eid=J(await s.Ejecutar(empresa.Id,user.Id,empty,true,default)).GetProperty("id").GetGuid();empty.Id=eid;empty.VersionEsperada=1;empty.Accion="Cerrar";empty.SolicitudId=Guid.NewGuid();empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,empty,true,default);empty.VersionEsperada=2;
 empty.Accion="Reabrir";empty.SolicitudId=Guid.NewGuid();await Falla(async()=>{await s.Ejecutar(empresa.Id,user.Id,empty,false,default);},"Reapertura exige motivo");empty.Motivo="Corregir";empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();await s.Ejecutar(empresa.Id,user.Id,empty,true,default);Check(!J(await s.Detalle(empresa.Id,eid,default)).GetProperty("cerrada").GetBoolean(),"Reapertura conserva cierre previo y vuelve a borrador");
 Check(await db.AsientosContables.CountAsync()==cantidadAsientos+1 && await db.DetallesAsiento.Where(x=>x.CuentaContableId==cuenta.Id).SumAsync(x=>x.Debe-x.Haber)==saldoInicial+10,"Conciliar no crea ni modifica asientos o saldos");
 empty.Accion="Guardar";empty.VersionEsperada=3;empty.Motivo="";empty.SolicitudId=Guid.NewGuid();empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();
 var tardio=new AsientoContable{EmpresaId=empresa.Id,PeriodoContableId=periodo.Id,Fecha=fecha,Numero=5,Concepto="Cambio tras revisión"};db.AsientosContables.Add(tardio);db.DetallesAsiento.Add(new(){AsientoContableId=tardio.Id,CuentaContableId=cuenta2.Id,Linea=1,Debe=10,DebeOriginal=10});db.DetallesAsiento.Add(new(){AsientoContableId=tardio.Id,CuentaContableId=contrapartida.Id,Linea=2,Haber=10,HaberOriginal=10});await db.SaveChangesAsync();
 await Falla(async()=>{await s.Ejecutar(empresa.Id,user.Id,empty,true,default);},"Huella obsoleta rechazada tras nuevo asiento");
 empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();
 var eventosAntes=await db.EventosConciliacion.CountAsync();
 async Task<object> Paralelo(){await using var contexto=new ApplicationDbContext(opciones);return await new ConciliacionesService(contexto).Ejecutar(empresa.Id,user.Id,empty,true,default);}
 var concurrentes=await Task.WhenAll(Paralelo(),Paralelo());
 Check(J(concurrentes[0]).GetProperty("version").GetInt32()==J(concurrentes[1]).GetProperty("version").GetInt32() && await db.EventosConciliacion.CountAsync()==eventosAntes+1,"Confirmaciones concurrentes idempotentes crean un solo evento");
 db.ChangeTracker.Clear();empty.VersionEsperada=4;empty.SolicitudId=Guid.NewGuid();empty.SaldoFinal=999;empty.HuellaEsperada=J(await s.Ejecutar(empresa.Id,user.Id,empty,false,default)).GetProperty("huella").GetString();
 await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER TR_EventoPrueba ON EventosConciliacion AFTER INSERT AS BEGIN THROW 51001, 'Fallo inducido solo en base temporal', 1; END");
 try{await s.Ejecutar(empresa.Id,user.Id,empty,true,default);throw new Exception("No hizo rollback");}catch(DbUpdateException){db.ChangeTracker.Clear();Check(await db.EventosConciliacion.CountAsync()==eventosAntes+1 && (await db.ConciliacionesBancarias.AsNoTracking().SingleAsync(x=>x.Id==eid)).Version==4,"Fallo de escritura revierte conciliación y evento juntos");}
 await db.Database.ExecuteSqlRawAsync("DROP TRIGGER TR_EventoPrueba");
 // Validación de documentos y agrupaciones sin alterar la base.
 var lineas=new[]{new ConciliacionesService.LineaLibro(Guid.NewGuid(),Guid.NewGuid(),1,fecha,"Entrada","E1",1,100,0,null)};
 ConciliacionRequest Caso()=>new(){Desde=fecha,Hasta=fecha,SaldoFinal=100,Documento=new(){Movimientos=[new(){Id=Guid.NewGuid(),Fecha=fecha,Concepto="Depósito",Importe=100}]}};
 var t=Caso();Check(!J(ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())).GetProperty("puedeCerrar").GetBoolean(),"No cierra banco sin relacionar aunque las cifras parezcan coincidir");
 t.Documento.Coincidencias=[new(){Banco=[t.Documento.Movimientos[0].Id],Libro=[lineas[0].Id]}];Check(J(ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())).GetProperty("puedeCerrar").GetBoolean(),"Coincidencia exacta al centavo");
 t.Documento.Coincidencias=[t.Documento.Coincidencias[0],t.Documento.Coincidencias[0]];await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())),"Duplicados en coincidencias rechazados");
 t=Caso();t.Documento.Movimientos[0].Importe=100.001m;await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())),"Rechaza fracciones menores al centavo");
 t=Caso();t.Documento.Movimientos[0].Fecha=fecha.AddDays(-1);await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())),"Rechaza fecha fuera del extracto");
 t=Caso();t.Documento.Coincidencias=[new(){Banco=[t.Documento.Movimientos[0].Id],Libro=[Guid.NewGuid()]}];await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())),"No relaciona líneas desconocidas");
 t=Caso();t.Documento.Coincidencias=[new(){Banco=[t.Documento.Movimientos[0].Id],Libro=[lineas[0].Id]}];await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>{lineas[0].Id})),"No reutiliza línea conciliada anteriormente");
 var l2=new ConciliacionesService.LineaLibro(Guid.NewGuid(),Guid.NewGuid(),2,fecha,"Segundo depósito","E2",1,25,0,null);t=Caso();t.SaldoFinal=125;t.Documento.Movimientos[0].Importe=125;t.Documento.Coincidencias=[new(){Banco=[t.Documento.Movimientos[0].Id],Libro=[lineas[0].Id,l2.Id]}];Check(J(ConciliacionesService.Calcular(t,[lineas[0],l2],new HashSet<Guid>())).GetProperty("puedeCerrar").GetBoolean(),"Un movimiento bancario concilia varias líneas del libro");
 t.Documento.Movimientos[0].Importe=124;await Falla(()=>Task.Run(()=>ConciliacionesService.Calcular(t,[lineas[0],l2],new HashSet<Guid>())),"Agrupación desigual rechazada");
 t=Caso();t.SaldoFinal=99;t.Documento.Coincidencias=[new(){Banco=[t.Documento.Movimientos[0].Id],Libro=[lineas[0].Id]}];Check(!J(ConciliacionesService.Calcular(t,lineas,new HashSet<Guid>())).GetProperty("puedeCerrar").GetBoolean(),"No cierra extracto cuyos saldos no cuadran");
 var member=new UsuarioEmpresa{EmpresaId=empresa.Id,UsuarioId=user.Id};var rol=new Rol{EmpresaId=empresa.Id,Nombre="Solo consulta"};var perm=new Permiso{Codigo=CatalogoPermisos.ConciliacionesVer,Nombre="Ver",Modulo="Contabilidad"};db.AddRange(member,rol,perm);db.AddRange(new UsuarioEmpresaRol{UsuarioEmpresaId=member.Id,RolId=rol.Id},new RolPermiso{RolId=rol.Id,PermisoId=perm.Id});await db.SaveChangesAsync();
 async Task<bool> Permitido(string action,string method){var http=new DefaultHttpContext();http.Request.Method=method;http.User=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,user.Id.ToString()),new Claim("empresaId",empresa.Id.ToString())},"test"));var route=new RouteData();route.Values["controller"]="Conciliaciones";route.Values["action"]=action;route.Values["empresaId"]=empresa.Id;var context=new AuthorizationFilterContext(new ActionContext(http,route,new ActionDescriptor()),new List<IFilterMetadata>());await new AccesoAplicacionFilter(db).OnAuthorizationAsync(context);return context.Result==null;}
 Check(await Permitido("Historial","GET"),"Consulta permitida con permiso ver");foreach(var accion in new[]{"Guardar","RevisarGuardar","Cerrar","RevisarCerrar","Reabrir","RevisarReabrir","RegistrarBanco","RevisarBanco","Descartar","RevisarDescartar"})Check(!await Permitido(accion,"POST"),"Solo consulta no permite "+accion);
 Check((await db.Database.GetPendingMigrationsAsync()).Count()==0,"Modelo y migración utilizados sin pendientes");
 Console.WriteLine($"Conciliaciones: {checks} comprobaciones aprobadas.");
} finally {
 if(!nombre.StartsWith("SistemaContable_ConciliacionesTests_",StringComparison.Ordinal))throw new Exception("Protección de base temporal");
 await db.Database.EnsureDeletedAsync();Console.WriteLine("Base temporal eliminada; SistemaContableDb no fue utilizada.");
}
