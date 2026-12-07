using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Claims;
using System.Drawing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FastReport;
using FastReport.Data;
using FastReport.Export.PdfSimple;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Reportes;
using SistemaContable.Api.Services.Inventario;
namespace SistemaContable.Api.Controllers;

public sealed record DatosFormato(Dictionary<string,string> Parametros,List<Dictionary<string,object?>> Lineas);
[ApiController][Route("api/empresas/{empresaId:guid}/reportes")]
public sealed partial class ReportesController(ApplicationDbContext db,IConfiguration config):ControllerBase {
 static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
 static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
 public static readonly Dictionary<string,(string Modulo,string Permiso)> Catalogo=new(){
  ["ReciboEducacion"]=("Educacion","educacion.ver"),["EstadoCuentaEducacion"]=("Educacion","educacion.ver"),["SolvenciaEducacion"]=("Educacion","educacion.ver"),
  ["Cotizacion"]=("Ventas","ventas.cotizaciones.ver"),["OrdenVenta"]=("Ventas","ventas.ordenes.ver"),["FacturaVenta"]=("Ventas","ventas.ordenes.ver"),["EntregaVenta"]=("Ventas","ventas.ordenes.ver"),
  ["NotaCreditoVenta"]=("Ventas","ventas.cobros.ver"),["ReciboCobro"]=("Ventas","ventas.cobros.ver"),["ReciboAnticipoCliente"]=("Ventas","ventas.cobros.ver"),["SaldoFavorCliente"]=("Ventas","ventas.cobros.ver"),["LiquidacionTarjetas"]=("Ventas","ventas.tarjetas.ver"),
  ["PagoProveedor"]=("Compras","compras.pagos.ver"),["ChequeProveedor"]=("Compras","compras.pagos.ver"),["OrdenProduccion"]=("Produccion","produccion.ver"),["Kardex"]=("Inventarios","inventario.movimientos.ver"),
  ["LibroDiario"]=("Contabilidad","contabilidad.asientos.ver"),["LibroMayor"]=("Contabilidad","contabilidad.asientos.ver"),["BalanceComprobacion"]=("Contabilidad","contabilidad.asientos.ver"),["BalanceGeneral"]=("Contabilidad","contabilidad.asientos.ver"),["EstadoResultados"]=("Contabilidad","contabilidad.asientos.ver"),
  ["ResumenVentas"]=("Ventas","ventas.ordenes.ver"),["ResumenCompras"]=("Compras","compras.facturas.ver")};
 static JsonObject Obj(object o)=>JsonSerializer.SerializeToNode(o,Json)!.AsObject();
 static string S(JsonNode? n)=>n is null?"":n is JsonValue v&&v.TryGetValue<decimal>(out var d)?d.ToString(Inv):n.ToString();
 static string Fecha(string s)=>DateOnly.TryParse(s,Inv,out var f)?f.ToString("dd/MM/yyyy"):s;
 static JsonNode? Parse(string s)=>JsonNode.Parse(s);
 T Ctrl<T>() where T:ControllerBase {var c=ActivatorUtilities.CreateInstance<T>(HttpContext.RequestServices);c.ControllerContext=ControllerContext;return c;}
 static JsonNode Nodo(IActionResult result)=>result is OkObjectResult ok?JsonSerializer.SerializeToNode(ok.Value,Json)!:throw new ArgumentException("No se pudo consultar el documento.");
 static JsonObject Find(JsonNode list,Guid id)=>list.AsArray().Select(x=>x!.AsObject()).SingleOrDefault(x=>S(x["id"])==id.ToString())??throw new KeyNotFoundException();
 [HttpGet("{formato}")]
 public async Task<IActionResult> Pdf(Guid empresaId,string formato,CancellationToken ct,Guid? id=null,DateOnly? desde=null,DateOnly? hasta=null,Guid? articuloId=null,Guid? bodegaId=null,Guid? cuentaId=null,string agrupacion="Dia") {
  if(!Catalogo.TryGetValue(formato,out var entrada))return NotFound();
  var acceso=new InicioController(db){ControllerContext=ControllerContext};
  var autorizado=await acceso.Puede(empresaId,entrada.Permiso,ct);
  if(!autorizado&&formato=="FacturaVenta"&&id is Guid facturaId)
  {
   var usuarioIdTexto=User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub");
   if(Guid.TryParse(usuarioIdTexto,out var usuarioId)&&await db.Usuarios.AsNoTracking().AnyAsync(x=>x.Id==usuarioId&&x.Activo&&x.TipoAcceso==TipoAccesoUsuario.Cajero,ct))
   {
    var auditoria=await db.PreparacionesFacturaVenta.AsNoTracking().Where(x=>x.Id==facturaId&&x.EmpresaId==empresaId).Select(x=>x.AuditoriaJson).SingleOrDefaultAsync(ct);
    if(auditoria!=null)try{autorizado=JsonSerializer.Deserialize<List<EventoVenta>>(auditoria,Json)?.Any(x=>x.UsuarioId==usuarioId)==true;}catch(JsonException){autorizado=false;}
   }
  }
  if(!autorizado||entrada.Modulo=="Contabilidad"&&!await acceso.Puede(empresaId,"contabilidad.cuentas.ver",ct))return Forbid();
  try{var datos=await Datos(empresaId,formato,id,desde,hasta,articuloId,bodegaId,cuentaId,agrupacion,ct);
   var raiz=Path.GetFullPath(config["Reportes:Directorio"]??"Reportes");var carpeta=CarpetasReportes.Empresa(raiz,empresaId);var ruta=carpeta==null?null:Path.Combine(carpeta,entrada.Modulo,formato+".frx");if(ruta==null||!System.IO.File.Exists(ruta))ruta=Path.Combine(raiz,"Originales",entrada.Modulo,formato+".frx");
   if(!System.IO.File.Exists(ruta))return Problem(statusCode:503,detail:"No se encuentra el formato editable de este reporte.");
   var logo=await db.ImagenesEmpresa.AsNoTracking().Where(x=>x.EmpresaId==empresaId).Select(x=>x.DataUrl).SingleOrDefaultAsync(ct)??"";
   var pdf=Generar(ruta,datos,logo);Response.Headers.CacheControl="no-store";return Ok(new{pdfBase64=Convert.ToBase64String(pdf),nombre=$"KENSEI {formato} {datos.Parametros.GetValueOrDefault("Numero","")}.pdf"});
  }catch(KeyNotFoundException){return NotFound();}catch(ArgumentException e){return BadRequest(e.Message);}
 }
 public static byte[] Generar(string ruta,DatosFormato datos,string logo="",Action<Report>? alPreparar=null){
  using var r=new Report();r.Load(ruta);
  foreach(Parameter p in r.Dictionary.Parameters)p.Value=datos.Parametros.GetValueOrDefault(p.Name,"");
  if(r.GetDataSource("Lineas") is TableDataSource source){var table=new DataTable("Lineas");foreach(Column c in source.Columns)table.Columns.Add(c.Name,c.DataType);foreach(var values in datos.Lineas){var row=table.NewRow();foreach(DataColumn col in table.Columns)if(values.TryGetValue(col.ColumnName,out var v)&&v!=null)row[col]=Convert.ChangeType(v,col.DataType,Inv);table.Rows.Add(row);}source.TableData="";source.StoreData=false;r.RegisterData(table,"Lineas");source.Table=table;source.Enabled=true;}
  using var imagenStream=string.IsNullOrEmpty(logo)?null:new MemoryStream(Convert.FromBase64String(logo[(logo.IndexOf(',')+1)..]));
  using var imagen=imagenStream==null?null:Image.FromStream(imagenStream);
  if(r.FindObject("Logo") is PictureObject pic){pic.Visible=imagen!=null;if(imagen!=null)pic.Image=imagen;}
  if(datos.Parametros.GetValueOrDefault("RegimenIva")=="Pequeno")foreach(var name in new[]{"TotalBase","TotalIva"})if(r.FindObject(name) is TextObject t)t.Visible=false;
  r.Prepare();alPreparar?.Invoke(r);using var stream=new MemoryStream();using var export=new PDFSimpleExport();r.Export(export,stream);return stream.ToArray();
 }
 [NonAction]public async Task<DatosFormato> Datos(Guid empresa,string formato,Guid? id,DateOnly? desde,DateOnly? hasta,Guid? articulo,Guid? bodega,Guid? cuenta,string agrupacion,CancellationToken ct){
  var e=await db.Empresas.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==empresa,ct)??throw new KeyNotFoundException();
  var p=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"Empresa",e.Nombre},{"NitEmpresa",e.Nit??""},{"AvisoVistaPrevia",""},{"Estado","Vigente"},{"Moneda","GTQ"},{"Fecha",DateTime.UtcNow.AddHours(-6).ToString("dd/MM/yyyy")}};var rows=new List<Dictionary<string,object?>>();
  if(formato is "ReciboEducacion" or "EstadoCuentaEducacion" or "SolvenciaEducacion")return await DatosEducacion(empresa,formato,id,p,ct);
  if(formato is "LibroDiario" or "LibroMayor" or "BalanceComprobacion" or "BalanceGeneral" or "EstadoResultados" or "ResumenVentas" or "ResumenCompras"){
   if(desde==null||hasta==null||desde>hasta||hasta.Value.Year>=9999)throw new ArgumentException("Selecciona un rango de fechas válido.");p["Desde"]=desde.Value.ToString("dd/MM/yyyy");p["Hasta"]=hasta.Value.ToString("dd/MM/yyyy");p["Fecha"]=p["Hasta"];
   if(formato.StartsWith("Resumen"))await Resumen(empresa,formato,desde.Value,hasta.Value,agrupacion,p,rows,ct);else await Libro(empresa,formato,desde.Value,hasta.Value,cuenta,p,rows,ct);
   return new(p,rows);
  }
  if(formato=="Kardex"){
   if(articulo==null||desde==null||hasta==null)throw new ArgumentException("Selecciona artículo y fechas.");
   var service=HttpContext.RequestServices.GetRequiredService<KardexInventarioService>();JsonObject? first=null;var page=1;
   do{var data=Obj(await service.ConsultarAsync(empresa,articulo.Value,bodega,desde.Value,hasta.Value,page,ct,completo:true));first??=data;foreach(var item in data["items"]!.AsArray()){var j=item!;rows.Add(new(){{"FechaMovimiento",DateTimeOffset.Parse(S(j["fecha"]),Inv).ToOffset(TimeSpan.FromHours(-6)).ToString("dd/MM/yyyy h:mm tt")},{"Documento",S(j["numero"])+" · "+S(j["referencia"])},{"Tipo",S(j["tipo"])},{"OrigenDestino",S(j["origen"])+" → "+S(j["destino"])},{"Entrada",decimal.Parse(S(j["entrada"]),Inv)},{"Salida",decimal.Parse(S(j["salida"]),Inv)},{"Saldo",decimal.Parse(S(j["saldo"]),Inv)}});}if(rows.Count>=int.Parse(S(first["total"])))break;page++;}while(page<=20000);
   foreach(var (dest,src) in new[]{("SaldoInicial","saldoInicial"),("TotalEntradas","entradas"),("TotalSalidas","salidas"),("SaldoFinal","saldoFinal"),("Bodega","bodega")})p[dest]=S(first![src]);p["Articulo"]=S(first!["articulo"]!["codigo"])+" · "+S(first["articulo"]!["nombre"]);p["Unidad"]=S(first["articulo"]!["unidad"]);p["Desde"]=desde.Value.ToString("dd/MM/yyyy");p["Hasta"]=hasta.Value.ToString("dd/MM/yyyy");return new(p,rows);
  }
  if(id==null||id==Guid.Empty)throw new ArgumentException("Selecciona un documento guardado.");JsonObject doc;
  switch(formato){
   case "FacturaVenta":{var f=await db.PreparacionesFacturaVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa,ct)??throw new KeyNotFoundException();doc=Obj(f);doc["datos"]=Parse(f.DatosJson);doc["estadoEntrega"]=f.Estado=="Anulada"?"Anulada":f.AuditoriaJson.Contains("Marcar como entregado")?"Entregado":"Pendiente de entrega";break;}
   case "Cotizacion":case "OrdenVenta":{var tipo=formato=="Cotizacion"?"Cotizacion":"Orden";var d=await db.DocumentosVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa&&x.Tipo==tipo,ct)??throw new KeyNotFoundException();doc=Obj(d);doc["datos"]=Parse(d.DatosJson);break;}
   case "EntregaVenta":doc=Find(Nodo(await Ctrl<EntregasVentaController>().Historial(empresa,ct)),id.Value);break;
   case "NotaCreditoVenta":doc=Find(Nodo(await Ctrl<NotasCreditoVentaController>().Historial(empresa,ct)),id.Value);break;
   case "ReciboAnticipoCliente":case "SaldoFavorCliente":{var a=await db.AnticiposCliente.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa,ct)??throw new KeyNotFoundException();if((formato=="SaldoFavorCliente")!=(a.Metodo=="SaldoFavor"))throw new ArgumentException("El comprobante no corresponde al tipo de anticipo.");doc=Find(Nodo(await Ctrl<AnticiposClienteController>().Consultar(empresa,ct,a.ClienteId)),id.Value);doc["lineas"]=doc["usos"]?.DeepClone();break;}
   case "LiquidacionTarjetas":{var d=await db.LiquidacionesTarjeta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa,ct)??throw new KeyNotFoundException();doc=Obj(d);doc["estado"]=d.Anulada?"ANULADA":"Vigente";break;}
   case "ReciboCobro":{var c=await db.CobrosVenta.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa,ct)??throw new KeyNotFoundException();doc=Obj(c);var deuda=await db.CuentasCobrarVenta.AsNoTracking().SingleAsync(x=>x.Id==c.CuentaCobrarId&&x.EmpresaId==empresa,ct);var f=await db.PreparacionesFacturaVenta.AsNoTracking().SingleAsync(x=>x.Id==deuda.FacturaId&&x.EmpresaId==empresa,ct);doc["datos"]=Parse(f.DatosJson);doc["facturaOrigen"]=f.Numero;doc["moneda"]=deuda.Moneda;doc["estado"]=c.Anulado?"ANULADO":"Vigente";doc["numero"]=c.Referencia;break;}
   case "PagoProveedor":case "ChequeProveedor":{var pago=await db.PagosProveedor.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.EmpresaId==empresa,ct)??throw new KeyNotFoundException();if(formato=="ChequeProveedor"&&pago.Metodo!="Cheque")throw new ArgumentException("El pago no fue registrado por cheque.");doc=Obj(pago);var f=await db.FacturasCompra.AsNoTracking().SingleAsync(x=>x.Id==pago.FacturaId&&x.EmpresaId==empresa,ct);var c=await db.CuentasContables.AsNoTracking().SingleAsync(x=>x.Id==pago.CuentaSalidaId&&x.EmpresaId==empresa,ct);var a=await db.AsientosContables.AsNoTracking().SingleAsync(x=>x.Id==pago.AsientoId&&x.EmpresaId==empresa,ct);var reversion=await db.ReversionesPagoProveedor.AsNoTracking().SingleOrDefaultAsync(x=>x.PagoId==id&&x.EmpresaId==empresa,ct);doc["proveedor"]=f.ProveedorNombre;doc["facturaOrigen"]=f.Referencia;doc["cuenta"]=c.Codigo+" · "+c.Nombre;doc["asiento"]=a.Numero;doc["numeroCheque"]=pago.Referencia;doc["reversion"]=reversion==null?"Sin reversión":$"{reversion.Fecha:dd/MM/yyyy} · {reversion.Usuario} · {reversion.Motivo}";doc["estado"]=reversion==null?"Vigente":"REVERTIDO";doc["numero"]=pago.Referencia;break;}
   case "OrdenProduccion":{var detail=Nodo(await Ctrl<ProduccionController>().Detalle(empresa,id.Value,ct));doc=detail["orden"]!.DeepClone().AsObject();doc["producto"]=detail["producto"]?.DeepClone();foreach(var key in new[]{"bodegaMateriales","bodegaTerminados","costoUnitario","precioVentaGTQ","numeroAsiento"})doc[key]=detail[key]?.DeepClone();doc["costoMateriales"]=S(doc["estado"])=="Pendiente"?detail["costoEstimado"]?.DeepClone():doc["costoTotal"]?.DeepClone();doc["lineas"]=detail["materiales"]?.DeepClone();break;}
   default:throw new ArgumentException("Formato no disponible.");
  }
  var datos=doc["datos"] as JsonObject??new JsonObject();
  foreach(var source in new[]{datos,doc})foreach(var val in source)if(val.Value is JsonValue)p[val.Key]=S(val.Value);
  p["Empresa"]=e.Nombre;p["NitEmpresa"]=e.Nit??"";p["AvisoVistaPrevia"]="";
  void Alias(string dest,params string[] source){foreach(var key in source)if(p.TryGetValue(key,out var value)&&value!=""){p[dest]=value;return;}}
  Alias("NitCliente","identificacion");p["IdentificacionAlterna"]=S(datos["tipoIdentificacion"])+" "+S(datos["numeroIdentificacion"]);Alias("Usuario","usuario","registradoPor");Alias("Vendedor","registradoPor","usuario");Alias("Iva","iva","impuesto");Alias("Origen","cotizacionOrigenNumero","ordenNumero");Alias("FacturaOrigen","facturaOrigen","facturaNumero");Alias("OrdenOrigen","ordenNumero");Alias("Bodega","bodegaNombre");Alias("CantidadProducir","cantidad");Alias("ConfirmadoPor","confirmadaPor");Alias("AnuladoPor","anuladaPor","anuladoPor");Alias("Asiento","asiento","numeroAsiento");Alias("PrecioVenta","precioVentaGTQ");
  foreach(var key in new[]{"Fecha","VigenciaHasta","Vencimiento"})if(p.ContainsKey(key))p[key]=Fecha(p[key]);
  p["Estado"]=p.GetValueOrDefault("Estado","Vigente");
  var list=doc["lineas"] as JsonArray??datos["lineas"] as JsonArray??new JsonArray();
  foreach(var line in list){var row=new Dictionary<string,object?>(StringComparer.OrdinalIgnoreCase);foreach(var val in line!.AsObject())if(val.Value is JsonValue v)row[val.Key]=v.TryGetValue<decimal>(out var num)?num:S(v);var nombre=S(line["nombre"]??line["articulo"]);row["Articulo"]=(S(line["codigo"])+" · "+nombre).Trim(' ','·');row["Material"]=row["Articulo"];if(row.TryGetValue("iva",out var iva))row["IvaPorcentaje"]=iva;rows.Add(row);}
  Alias("Receta","recetaNombre");
  if(formato=="OrdenProduccion"){
   p["Fecha"]=DateTimeOffset.Parse(S(doc["createdAtUtc"]),Inv).ToOffset(TimeSpan.FromHours(-6)).ToString("dd/MM/yyyy h:mm tt");
   if(list.Any(l=>l?["valor"]==null)){p["CostoMateriales"]=p["CostoUnitario"]="Pendiente de valoración";p["Observaciones"]="Hay materiales sin valoración conciliada. Los importes en blanco no equivalen a costo cero.";}
  }
  if(p.GetValueOrDefault("RegimenIva")=="Pequeno")p["Observaciones"]=p.GetValueOrDefault("Observaciones","")+"\nRégimen pequeño contribuyente. No genera derecho a crédito fiscal.";
  if(p["Estado"].StartsWith("Anulad",StringComparison.OrdinalIgnoreCase)||p["Estado"]=="REVERTIDO"){p["AvisoVistaPrevia"]="DOCUMENTO "+(p["Estado"]=="REVERTIDO"?"REVERTIDO":"ANULADO");p["Observaciones"]=p.GetValueOrDefault("Observaciones","")+"\n"+p.GetValueOrDefault("MotivoAnulacion","");if(p["Estado"]!="REVERTIDO")p["Estado"]="DOCUMENTO ANULADO";}
  return new(p,rows);
 }
}
