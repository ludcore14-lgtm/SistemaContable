using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FastReport;
using FastReport.Data;
using FastReport.Export.PdfSimple;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Services.Reportes;

namespace SistemaContable.Api.Controllers;
public sealed record EntradaCatalogoReporte(string Id,string Nombre,string Modulo,string Archivo,string Origen,bool Activo=true,string? Sql=null,string Fuente="Datos",ParametroReporte[]? Filtros=null,string[]? Permisos=null);
public sealed record GuardarReporte(EntradaCatalogoReporte Reporte,string Revision,string? FrxBase64=null,Dictionary<string,string?>? Valores=null);
public sealed record ProbarReporte(EntradaCatalogoReporte Reporte,Dictionary<string,string?> Valores);
public sealed partial class ReportesController
{
    static readonly string[] ModulosCatalogo=["Educacion","Consultas","Agenda","Ventas","Compras","Inventarios","Contabilidad","Produccion","Clientes / proveedores","FEL","Administracion","Recursos Humanos"];
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid,SemaphoreSlim> CandadosCatalogo=new();
    string RaizCatalogo=>Path.GetFullPath(config["Reportes:Directorio"]??"Reportes");
    string? CarpetaCatalogo(Guid empresa)=>CarpetasReportes.Empresa(RaizCatalogo,empresa);
    static string CarpetaModulo(string modulo)=>modulo=="Clientes / proveedores"?"ClientesProveedores":modulo;
    string RevisionCatalogo(Guid empresa){var dir=CarpetaCatalogo(empresa);var p=dir==null?null:Path.Combine(dir,"Catalogo.json");return p!=null&&System.IO.File.Exists(p)?Convert.ToHexString(SHA256.HashData(System.IO.File.ReadAllBytes(p))):"nuevo";}
    List<EntradaCatalogoReporte> LeerCatalogo(Guid empresaId,bool incluirInactivos=false){
        var dir=CarpetaCatalogo(empresaId);var path=dir==null?null:Path.Combine(dir,"Catalogo.json");
        if(path==null||!System.IO.File.Exists(path))return new();
        var entries=JsonSerializer.Deserialize<List<EntradaCatalogoReporte>>(System.IO.File.ReadAllText(path),Json)??new();
        if(entries.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=entries.Count)throw new ArgumentException("Hay identificadores repetidos en el catálogo.");
        foreach(var e in entries)ValidarEntrada(e);
        return incluirInactivos?entries:entries.Where(x=>x.Activo).ToList();
    }
    static void ValidarEntrada(EntradaCatalogoReporte e){
        if(!Regex.IsMatch(e.Id??"","^[A-Za-z][A-Za-z0-9_-]{0,79}$")||string.IsNullOrWhiteSpace(e.Nombre)||e.Nombre.Length>160||!ModulosCatalogo.Contains(e.Modulo)||!Regex.IsMatch(e.Archivo??"",@"^[A-Za-z0-9][A-Za-z0-9 _-]{0,99}\.frx$")||e.Origen is not("ConsultasPacientes" or "Sql")||e.Origen=="ConsultasPacientes"&&e.Modulo!="Consultas")throw new ArgumentException("Revisa el identificador, nombre, módulo y archivo del reporte.");
        if(e.Origen=="Sql"&&(!ReportesSql.NombreValido(e.Fuente)||string.IsNullOrWhiteSpace(e.Sql)))throw new ArgumentException("Escribe la consulta y un nombre de fuente válido.");
        ReportesSql.ValidarParametros(e.Filtros??[]);
    }
    async Task<bool> AdminCatalogo(CancellationToken ct)=>Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)??User.FindFirstValue("sub"),out var id)&&await db.Usuarios.AsNoTracking().AnyAsync(u=>u.Id==id&&u.Activo&&u.EsSuperUsuario,ct);
    PlanReporte? Plan(EntradaCatalogoReporte e)=>e.Origen=="Sql"?ReportesSql.Analizar(e.Sql!,e.Filtros??[],ReportesSql.Esquema(db)):null;
    async Task<bool> PuedeCatalogo(Guid empresa,EntradaCatalogoReporte e,PlanReporte? plan,CancellationToken ct){
        var p=plan?.Permisos??["consultas.ver"];
        var acceso=new InicioController(db){ControllerContext=ControllerContext};
        foreach(var codigo in p.Concat(e.Permisos??[]).Distinct())if(!await acceso.Puede(empresa,codigo,ct))return false;
        return true;
    }
    [HttpGet("catalogo")]
    public async Task<IActionResult> ListarCatalogo(Guid empresaId,CancellationToken ct){
        Response.Headers.CacheControl="no-store";
        try{var result=new List<object>();foreach(var e in LeerCatalogo(empresaId)){var plan=Plan(e);if(await PuedeCatalogo(empresaId,e,plan,ct))result.Add(new{e.Id,e.Nombre,e.Modulo,parametros=e.Origen=="ConsultasPacientes"?new[]{"desde","hasta"}:Array.Empty<string>(),filtros=e.Filtros??[]});}return Ok(result);}
        catch(ArgumentException e){return BadRequest(e.Message);}catch(JsonException){return Problem(statusCode:503,detail:"El catálogo de reportes tiene un formato inválido.");}
    }
    [HttpGet("catalogo/gestion")]
    public async Task<IActionResult> GestionCatalogo(Guid empresaId,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();Response.Headers.CacheControl="no-store";
        try{return Ok(new{reportes=LeerCatalogo(empresaId,true),revision=RevisionCatalogo(empresaId),modulos=ModulosCatalogo,tablas=ReportesSql.Esquema(db),permisos=await db.Permisos.AsNoTracking().Where(p=>p.Activo).OrderBy(p=>p.Modulo).ThenBy(p=>p.Nombre).Select(p=>new{p.Codigo,p.Nombre,p.Modulo}).ToListAsync(ct)});}catch(ArgumentException e){return BadRequest(e.Message);}
    }
    [HttpGet("catalogo/plantilla/{orientacion}")]
    public async Task<IActionResult> DescargarBase(Guid empresaId,string orientacion,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();if(orientacion is not("Vertical" or "Horizontal"))return NotFound();
        var path=Path.Combine(RaizCatalogo,"Plantillas","Base"+orientacion+".frx");if(!System.IO.File.Exists(path))return NotFound();
        return Ok(new{nombre="Base"+orientacion+".frx",frxBase64=Convert.ToBase64String(await System.IO.File.ReadAllBytesAsync(path,ct))});
    }
    async Task<DataTable> DatosCatalogo(Guid empresa,EntradaCatalogoReporte e,PlanReporte? plan,Dictionary<string,string?> valores,DateOnly? desde,DateOnly? hasta,CancellationToken ct){
        var licencias = new SistemaContable.Api.Services.Seguridad.LicenciasService(db, config);
        foreach(var codigo in (plan?.Permisos ?? ["consultas.ver"]).Concat(e.Permisos ?? []).Distinct()) if(!await licencias.Permite(empresa,codigo,ct)) throw new ArgumentException("El reporte requiere un módulo no contratado en esta empresa.");
        if(plan==null)return await ConsultasParaCatalogo(empresa,desde,hasta,ct);
        var cotizaciones=await new InicioController(db){ControllerContext=ControllerContext}.Puede(empresa,"ventas.cotizaciones.ver",ct);
        return await ReportesSql.Consultar(db,empresa,plan,e.Filtros??[],valores,e.Fuente,ct,cotizaciones);
    }
    [HttpPost("catalogo/probar")]
    public async Task<IActionResult> ProbarCatalogo(Guid empresaId,ProbarReporte input,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();Response.Headers.CacheControl="no-store";
        try{ValidarEntrada(input.Reporte);var plan=Plan(input.Reporte);var table=await DatosCatalogo(empresaId,input.Reporte,plan,input.Valores,null,null,ct);
            return Ok(new{columnas=table.Columns.Cast<DataColumn>().Select(c=>new{nombre=c.ColumnName,tipo=c.DataType.Name}),total=table.Rows.Count,filas=table.Rows.Cast<DataRow>().Take(50).Select(row=>table.Columns.Cast<DataColumn>().ToDictionary(c=>c.ColumnName,c=>row[c]==DBNull.Value?null:row[c])),permisosNecesarios=plan?.Permisos??["consultas.ver"]});
        }catch(ArgumentException e){return BadRequest(e.Message);}catch(OperationCanceledException) when(!ct.IsCancellationRequested){return BadRequest("La consulta superó el tiempo máximo. Reduce el período o simplifica el SELECT.");}catch(Microsoft.Data.SqlClient.SqlException){return BadRequest("No se pudo ejecutar el SELECT. Revisa columnas, alias y tipos de parámetros. También puede haberse alcanzado el tiempo máximo.");}
    }
    string RutaFormato(string carpeta,EntradaCatalogoReporte e){
        var dir=Path.Combine(carpeta,CarpetaModulo(e.Modulo));var path=Path.Combine(dir,e.Archivo);
        if((Directory.Exists(dir)&&(System.IO.File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)||(System.IO.File.Exists(path)&&(System.IO.File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0))throw new ArgumentException("No se permiten enlaces en la ruta del formato.");
        return path;
    }
    [HttpPut("catalogo/gestion/{reporteId}")][RequestSizeLimit(12000000)]
    public async Task<IActionResult> GuardarCatalogo(Guid empresaId,string reporteId,GuardarReporte input,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();var gate=CandadosCatalogo.GetOrAdd(empresaId,_=>new(1,1));await gate.WaitAsync(ct);
        try{
            var e=input.Reporte;ValidarEntrada(e);if(e.Id!=reporteId)return BadRequest("El identificador no coincide.");
            var plan=Plan(e);var datosValidacion=plan==null?null:await DatosCatalogo(empresaId,e,plan,input.Valores??new(),null,null,ct);foreach(var codigo in e.Permisos??[])if(!await db.Permisos.AnyAsync(p=>p.Codigo==codigo&&p.Activo,ct))return BadRequest("Hay un permiso adicional inexistente o inactivo.");
            if(input.Revision!=RevisionCatalogo(empresaId))return Conflict("El catálogo cambió. Actualiza antes de guardar para no sobrescribir otro cambio.");
            var entries=LeerCatalogo(empresaId,true);var anterior=entries.SingleOrDefault(x=>x.Id==e.Id);
            if(entries.Any(x=>x.Id!=e.Id&&x.Modulo==e.Modulo&&x.Archivo.Equals(e.Archivo,StringComparison.OrdinalIgnoreCase)))return Conflict("Otro reporte ya utiliza ese archivo.");
            var carpeta=CarpetaCatalogo(empresaId);
            if(carpeta==null){
                var company=await db.Empresas.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==empresaId&&x.Activa,ct);if(company==null)return NotFound();
                var name=string.Concat(company.Nombre.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c)).Trim().Trim('.');if(name.Length==0)name="Empresa";if(name.Length>100)name=name[..100];
                carpeta=Path.Combine(RaizCatalogo,"Empresas",name);if(Directory.Exists(carpeta))carpeta+="_"+empresaId.ToString("N")[..8];Directory.CreateDirectory(carpeta);await System.IO.File.WriteAllTextAsync(Path.Combine(carpeta,"Empresa.json"),JsonSerializer.Serialize(new CarpetasReportes.EmpresaReporte(empresaId,company.Nombre),Json),ct);
            }
            var ruta=RutaFormato(carpeta,e);byte[] contenido;
            if(input.FrxBase64!=null){try{contenido=Convert.FromBase64String(input.FrxBase64);}catch(FormatException){return BadRequest("El archivo FRX no es válido.");}if(contenido.Length>6000000)return BadRequest("El formato debe ocupar como máximo 6 MB.");
                if(System.IO.File.Exists(ruta)&&!(anterior?.Modulo==e.Modulo&&anterior.Archivo.Equals(e.Archivo,StringComparison.OrdinalIgnoreCase)))return Conflict("El archivo ya existe. Usa otro nombre o registra el existente sin reemplazarlo.");
            }else{
                if(System.IO.File.Exists(ruta))contenido=await System.IO.File.ReadAllBytesAsync(ruta,ct);
                else{if(plan==null)return BadRequest("Carga el archivo FRX.");contenido=CrearFormatoInicial(e,datosValidacion!);}
            }
            var xml=CargarFormato(contenido);ValidarFormato(xml,e.Origen=="Sql"?e.Fuente:"ConsultasPacientes",datosValidacion);
            var backups=Path.Combine(carpeta,"Respaldos","Catalogo",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff"));Directory.CreateDirectory(backups);
            var catalogPath=Path.Combine(carpeta,"Catalogo.json");if(System.IO.File.Exists(catalogPath))System.IO.File.Copy(catalogPath,Path.Combine(backups,"Catalogo.json"));
            var old=System.IO.File.Exists(ruta)?await System.IO.File.ReadAllBytesAsync(ruta,ct):null;if(old!=null)await System.IO.File.WriteAllBytesAsync(Path.Combine(backups,e.Archivo),old,ct);
            entries.RemoveAll(x=>x.Id==e.Id);entries.Add(e);
            var temp=catalogPath+"."+Guid.NewGuid().ToString("N")+".tmp";Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
            try{
                // Both representations are validated before replacing either file. Restore FRX if catalog replacement fails.
                if(input.FrxBase64!=null||old==null)await EscribirAtomico(ruta,contenido,ct);
                await System.IO.File.WriteAllTextAsync(temp,JsonSerializer.Serialize(entries,Json),ct);System.IO.File.Move(temp,catalogPath,true);
            }catch{if(input.FrxBase64!=null||old==null){if(old!=null)await EscribirAtomico(ruta,old,CancellationToken.None);else System.IO.File.Delete(ruta);}throw;}
            finally{if(System.IO.File.Exists(temp))System.IO.File.Delete(temp);}
            return Ok(new{revision=RevisionCatalogo(empresaId),message="Reporte guardado. Ya está disponible en su módulo según los permisos."});
        }catch(ArgumentException e){return BadRequest(e.Message);}catch(System.Xml.XmlException){return BadRequest("El archivo no contiene un formato FRX válido.");}catch(OperationCanceledException) when(!ct.IsCancellationRequested){return BadRequest("La consulta superó el tiempo máximo. Reduce el período o simplifica el SELECT.");}catch(Microsoft.Data.SqlClient.SqlException){return BadRequest("Revisa las columnas, alias y valores de prueba de la consulta.");}finally{gate.Release();}
    }
    [HttpDelete("catalogo/gestion/{reporteId}")]
    public async Task<IActionResult> EliminarCatalogo(Guid empresaId,string reporteId,[FromQuery]string revision,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();
        var gate=CandadosCatalogo.GetOrAdd(empresaId,_=>new(1,1));await gate.WaitAsync(ct);
        try{
            if(revision!=RevisionCatalogo(empresaId))return Conflict("El catálogo cambió. Actualiza antes de eliminar.");
            var entries=LeerCatalogo(empresaId,true);var e=entries.SingleOrDefault(x=>x.Id==reporteId);if(e==null)return NotFound();
            var carpeta=CarpetaCatalogo(empresaId)!;var catalogPath=Path.Combine(carpeta,"Catalogo.json");
            var backup=Path.Combine(carpeta,"Respaldos","Catalogo",DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff")+"_eliminado");Directory.CreateDirectory(backup);
            System.IO.File.Copy(catalogPath,Path.Combine(backup,"Catalogo.json"));
            entries.Remove(e);
            await EscribirAtomico(catalogPath,JsonSerializer.SerializeToUtf8Bytes(entries,Json),ct);
            return Ok(new{message="Reporte eliminado del catálogo. El formato FRX y el respaldo se conservaron.",revision=RevisionCatalogo(empresaId)});
        }catch(ArgumentException e){return BadRequest(e.Message);}finally{gate.Release();}
    }
    [HttpGet("catalogo/gestion/{reporteId}/formato")]
    public async Task<IActionResult> DescargarFormato(Guid empresaId,string reporteId,CancellationToken ct){
        if(!await AdminCatalogo(ct))return Forbid();Response.Headers.CacheControl="no-store";
        var e=LeerCatalogo(empresaId,true).SingleOrDefault(x=>x.Id==reporteId);if(e==null)return NotFound();var ruta=RutaFormato(CarpetaCatalogo(empresaId)!,e);if(!System.IO.File.Exists(ruta))return NotFound();return Ok(new{nombre=e.Archivo,frxBase64=Convert.ToBase64String(await System.IO.File.ReadAllBytesAsync(ruta,ct))});
    }
    internal byte[] CrearFormatoInicial(EntradaCatalogoReporte e,DataTable tabla){
        if(tabla.Columns.Count>12)throw new ArgumentException("Para más de 12 columnas, carga un formato personalizado.");
        var orientacion=tabla.Columns.Count>6?"Horizontal":"Vertical";var path=Path.Combine(RaizCatalogo,"Plantillas","Base"+orientacion+".frx");if(!System.IO.File.Exists(path))throw new ArgumentException("No se encuentra la plantilla base de diseño KENSEI.");
        var xml=CargarFormato(System.IO.File.ReadAllBytes(path));LimpiarFuentes(xml);var d=xml.Root!.Element("Dictionary")!;
        var source=new XElement("TableDataSource",new XAttribute("Name",e.Fuente),new XAttribute("ReferenceName",e.Fuente),new XAttribute("DataType","System.Int32"),new XAttribute("Enabled","true"));
        foreach(DataColumn col in tabla.Columns)source.Add(new XElement("Column",new XAttribute("Name",col.ColumnName),new XAttribute("DataType",col.DataType.FullName!)));d.AddFirst(source);
        var band=xml.Descendants("DataBand").First();band.SetAttributeValue("DataSource",e.Fuente);var page=xml.Descendants("ReportPage").First();double Measure(string name,double fallback)=>double.TryParse((string?)page.Attribute(name),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var number)?number:fallback;var width=(Measure("PaperWidth",210)-Measure("LeftMargin",15)-Measure("RightMargin",15))*3.78;var w=width/tabla.Columns.Count;
        band.Elements("TextObject").Remove();var header=band.Element("DataHeaderBand")!;header.Elements().Remove();
        foreach(DataColumn col in tabla.Columns){var i=col.Ordinal;var left=(w*i).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);var size=w.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
            header.Add(new XElement("TextObject",new XAttribute("Name","CabCol"+i),new XAttribute("Left",left),new XAttribute("Width",size),new XAttribute("Height","38"),new XAttribute("Text",col.ColumnName),new XAttribute("Fill.Color","226, 239, 245"),new XAttribute("Font","Arial, 9pt, style=Bold"),new XAttribute("Padding","5, 5, 5, 5"),new XAttribute("CanGrow","true")));
            var text=new XElement("TextObject",new XAttribute("Name","DatoCol"+i),new XAttribute("Left",left),new XAttribute("Width",size),new XAttribute("Height","28"),new XAttribute("Text","["+e.Fuente+"."+col.ColumnName+"]"),new XAttribute("Font","Arial, 9pt"),new XAttribute("Padding","5, 4, 5, 4"),new XAttribute("CanGrow","true"),new XAttribute("GrowToBottom","true"));
            if(col.DataType==typeof(DateTime)){text.SetAttributeValue("Format","Date");text.SetAttributeValue("Format.Format","d");}band.AddFirst(text);
        }
        foreach(var t in xml.Descendants("TextObject").ToList()){var text=(string?)t.Attribute("Text")??"";if(text.Contains("[Total]")||text.Contains("[Numero]")||text.Contains("[Moneda]")){t.Remove();continue;}if(t.Attribute("Name")?.Value=="Titulo")t.SetAttributeValue("Text","[TituloReporte]");}
        var cabecera=xml.Descendants("ReportTitleBand").FirstOrDefault();if(cabecera!=null){cabecera.Add(new XElement("TextObject",new XAttribute("Name","FechaCatalogo"),new XAttribute("Left","12"),new XAttribute("Top","165"),new XAttribute("Width",(width-24).ToString(System.Globalization.CultureInfo.InvariantCulture)),new XAttribute("Height","22"),new XAttribute("Text","Fecha de emisión: [Fecha]"),new XAttribute("Font","Arial, 10pt")));cabecera.Add(new XElement("TextObject",new XAttribute("Name","AutorCatalogo"),new XAttribute("Left","12"),new XAttribute("Top","193"),new XAttribute("Width",(width-24).ToString(System.Globalization.CultureInfo.InvariantCulture)),new XAttribute("Height","22"),new XAttribute("Text","Generado por: [Usuario]"),new XAttribute("Font","Arial, 10pt")));}var resumen=xml.Descendants("ReportSummaryBand").FirstOrDefault();if(resumen!=null){resumen.SetAttributeValue("PrintOnBottom","true");resumen.SetAttributeValue("CanBreak","false");resumen.SetAttributeValue("Height","90");foreach(var txt in resumen.Elements("TextObject")){var n=(string?)txt.Attribute("Name");txt.SetAttributeValue("Top",n=="UsuarioTexto"?"30":n=="NotaDocumento"?"55":"0");}}
        foreach(var p in d.Elements("Parameter"))p.SetAttributeValue("AsString",p.Attribute("Name")?.Value=="TituloReporte"?e.Nombre:"");
        using var stream=new MemoryStream();xml.Save(stream);return stream.ToArray();
    }
    static async Task EscribirAtomico(string path,byte[] bytes,CancellationToken ct){var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{await System.IO.File.WriteAllBytesAsync(temp,bytes,ct);System.IO.File.Move(temp,path,true);}finally{if(System.IO.File.Exists(temp))System.IO.File.Delete(temp);}}
    [HttpGet("catalogo/{reporteId}")]
    public async Task<IActionResult> PdfCatalogo(Guid empresaId,string reporteId,CancellationToken ct,DateOnly? desde=null,DateOnly? hasta=null){
        Response.Headers.CacheControl="no-store";
        try{var e=LeerCatalogo(empresaId).SingleOrDefault(x=>x.Id==reporteId);if(e==null)return NotFound();var plan=Plan(e);if(!await PuedeCatalogo(empresaId,e,plan,ct))return Forbid();
            if(e.Origen=="ConsultasPacientes"&&((desde==null)!=(hasta==null)||desde>hasta))return BadRequest("Selecciona ambas fechas en orden o deja el período sin filtro.");
            var carpeta=CarpetaCatalogo(empresaId)!;var ruta=RutaFormato(carpeta,e);if(!System.IO.File.Exists(ruta))return Problem(statusCode:503,detail:"No se encuentra el formato del reporte.");
            var valores=Request.Query.ToDictionary(x=>x.Key,x=>(string?)x.Value.ToString(),StringComparer.OrdinalIgnoreCase);
            var tabla=await DatosCatalogo(empresaId,e,plan,valores,desde,hasta,ct);var empresa=await db.Empresas.AsNoTracking().SingleAsync(x=>x.Id==empresaId,ct);
            var usuario=User.FindFirstValue(ClaimTypes.NameIdentifier);var nombre=await db.Usuarios.AsNoTracking().Where(x=>x.Id.ToString()==usuario).Select(x=>(x.Nombre+" "+x.Apellidos).Trim()).FirstOrDefaultAsync(ct)??User.Identity?.Name??"";
            var parametros=new Dictionary<string,string>{{"Empresa",empresa.Nombre},{"EmpresaId",empresaId.ToString()},{"NitEmpresa",empresa.Nit??""},{"TituloReporte",e.Nombre},{"Fecha",DateTime.UtcNow.AddHours(-6).ToString("dd/MM/yyyy")},{"Usuario",nombre},{"Observaciones",desde==null?"":$"Del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}"},{"AvisoVistaPrevia",tabla.Rows.Count==0?"Sin resultados":""}};
            foreach(var p in e.Filtros??[])parametros[p.Nombre]=valores.GetValueOrDefault(p.Nombre)??p.Predeterminado??"";
            var logo=await db.ImagenesEmpresa.AsNoTracking().Where(x=>x.EmpresaId==empresaId).Select(x=>x.DataUrl).SingleOrDefaultAsync(ct)??"";
            var pdf=GenerarCatalogo(ruta,tabla,parametros,logo);return Ok(new{pdfBase64=Convert.ToBase64String(pdf),nombre=$"KENSEI {e.Id}.pdf"});
        }catch(ArgumentException e){return BadRequest(e.Message);}catch(JsonException){return Problem(statusCode:503,detail:"El catálogo tiene un formato inválido.");}catch(OperationCanceledException) when(!ct.IsCancellationRequested){return BadRequest("La consulta superó el tiempo máximo. Reduce el período o simplifica el SELECT.");}catch(Microsoft.Data.SqlClient.SqlException){return BadRequest("No se pudo generar el reporte. Revisa los parámetros o reduce el período.");}
    }
    [NonAction]public async Task<DataTable> ConsultasParaCatalogo(Guid empresaId,DateOnly? desde,DateOnly? hasta,CancellationToken ct){
        var consulta=from p in db.PacientesConsulta.AsNoTracking() join q in db.ConsultasAgenda.AsNoTracking() on new{p.EmpresaId,PacienteId=p.Id} equals new{q.EmpresaId,q.PacienteId} where p.EmpresaId==empresaId&&(desde==null||q.Fecha>=desde)&&(hasta==null||q.Fecha<=hasta) orderby q.Fecha descending,p.Nombre,q.Id select new{Paciente=p.Nombre,FechaConsulta=q.Fecha,q.Profesional,q.Motivo};
        var rows=await consulta.Take(10001).ToListAsync(ct);if(rows.Count>10000)throw new ArgumentException("El reporte supera 10 000 consultas. Reduce el rango de fechas.");var t=new DataTable("ConsultasPacientes");t.Columns.Add("Paciente",typeof(string));t.Columns.Add("FechaConsulta",typeof(DateTime));t.Columns.Add("Profesional",typeof(string));t.Columns.Add("Motivo",typeof(string));foreach(var f in rows)t.Rows.Add(f.Paciente,f.FechaConsulta.ToDateTime(TimeOnly.MinValue),f.Profesional,f.Motivo);return t;
    }
    static XDocument CargarFormato(byte[] bytes){using var stream=new MemoryStream(bytes);using var reader=System.Xml.XmlReader.Create(stream,new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=8000000});return XDocument.Load(reader);}
    static void LimpiarFuentes(XDocument xml){var d=xml.Root?.Element("Dictionary")??throw new ArgumentException("El formato no tiene diccionario.");foreach(var c in d.Elements().Where(x=>x.Name.LocalName.EndsWith("DataConnection")||x.Name.LocalName=="TableDataSource").ToList())c.Remove();xml.Root!.Elements("ScriptText").Remove();}
    static void ValidarFormato(XDocument original,string fuente,DataTable? tabla){
        var xml=new XDocument(original);if(xml.Root?.Name!="Report")throw new ArgumentException("El archivo no es un formato FastReport.");LimpiarFuentes(xml);
        var permitidos=new HashSet<string>{"Report","Dictionary","ReportPage","Parameter","Column","ReportTitleBand","ReportSummaryBand","PageHeaderBand","PageFooterBand","ColumnHeaderBand","ColumnFooterBand","DataBand","DataHeaderBand","DataFooterBand","GroupHeaderBand","GroupFooterBand","ChildBand","OverlayBand","TextObject","PictureObject","ShapeObject","LineObject","TableObject","TableColumn","TableRow","TableCell","Styles","Style","Sort","SortCollection"};
        foreach(var node in xml.Descendants()){
            if(!permitidos.Contains(node.Name.LocalName))throw new ArgumentException("Objeto no habilitado en formatos personalizados: "+node.Name.LocalName);
            if(node.Name.LocalName=="Parameter" && node.Attribute("DataType") is {} dataType && !new[]{"System.String","System.Boolean","System.Int32","System.Int64","System.Decimal","System.Double","System.Single","System.DateTime","System.Guid"}.Contains(dataType.Value))throw new ArgumentException("Tipo de parámetro no habilitado en el formato.");
        }
        foreach(var element in xml.Descendants())foreach(var a in element.Attributes()){
            var name=a.Name.LocalName;if(name.EndsWith("Event")||name.EndsWith("Expression")||name is "ImageLocation" or "Hyperlink.Value" or "DataColumn")if(!string.IsNullOrEmpty(a.Value))throw new ArgumentException("El formato usa scripts, expresiones avanzadas o archivos externos. Usa campos y parámetros simples.");
            foreach(Match match in Regex.Matches(a.Value,@"\[([^\[\]]*)\]")){
                var v=match.Groups[1].Value;var parts=v.Split('.');if(v is "Page#" or "TotalPages#")continue;
                if(parts.Length>2||parts.Any(p=>!ReportesSql.NombreValido(p))||parts.Length==2&&parts[0]!=fuente)throw new ArgumentException("Los campos del formato deben usar la fuente "+fuente+" y expresiones simples, por ejemplo ["+fuente+".Nombre].");
                if(tabla!=null&&parts.Length==2&&!tabla.Columns.Contains(parts[1]))throw new ArgumentException("El SELECT no devuelve la columna usada en el formato: "+parts[1]);
            }
        }
    }
    [NonAction]public static byte[] GenerarCatalogo(string ruta,DataTable tabla,Dictionary<string,string> parametros,string logo="",Action<Report>? alPreparar=null){
        var fuente=tabla.TableName;var xml=CargarFormato(System.IO.File.ReadAllBytes(ruta));ValidarFormato(xml,fuente,tabla);LimpiarFuentes(xml);var dictionary=xml.Root!.Element("Dictionary")!;
        var definition=new XElement("TableDataSource",new XAttribute("Name",fuente),new XAttribute("ReferenceName",fuente),new XAttribute("DataType","System.Int32"),new XAttribute("Enabled","true"));foreach(DataColumn c in tabla.Columns)definition.Add(new XElement("Column",new XAttribute("Name",c.ColumnName),new XAttribute("DataType",c.DataType.FullName!)));dictionary.AddFirst(definition);
        foreach(var band in xml.Descendants("DataBand"))band.SetAttributeValue("DataSource",fuente);
        using var stream=new MemoryStream();xml.Save(stream);stream.Position=0;using var r=new Report();r.Load(stream);foreach(Parameter p in r.Dictionary.Parameters)p.Value=parametros.GetValueOrDefault(p.Name,"");var source=(TableDataSource)r.GetDataSource(fuente);r.RegisterData(tabla,fuente);source.Table=tabla;source.Enabled=true;
        using var imageStream=string.IsNullOrEmpty(logo)?null:new MemoryStream(Convert.FromBase64String(logo[(logo.IndexOf(',')+1)..]));using var image=imageStream==null?null:System.Drawing.Image.FromStream(imageStream);if(r.FindObject("Logo") is PictureObject pic){pic.Visible=image!=null;if(image!=null)pic.Image=image;}
        r.Prepare();alPreparar?.Invoke(r);using var output=new MemoryStream();using var export=new PDFSimpleExport();r.Export(export,output);return output.ToArray();
    }
}

