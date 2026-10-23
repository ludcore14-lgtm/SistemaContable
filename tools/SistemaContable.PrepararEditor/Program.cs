using System.Data;
using System.Globalization;
using System.Xml.Linq;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using FastReport.Utils;
using SistemaContable.Api.Controllers;
using SistemaContable.Api.Data;
using SistemaContable.Api.Extensions;

// Local administrator utility: no HTTP identity, authentication changes, migrations or writes to SQL.
try { await Run(args); } catch(Exception e) { Console.Error.WriteLine("No se preparó la vista previa: "+e.Message);Environment.ExitCode=1; }
static async Task Run(string[] args){
 string Arg(string name){var n=Array.IndexOf(args,name);return n>=0&&n+1<args.Length?args[n+1]:throw new ArgumentException("Falta "+name);}
 var file=Path.GetFullPath(Arg("--archivo"));var empresa=Guid.Parse(Arg("--empresa"));var root=Path.GetFullPath(Arg("--raiz"));
 var connection=Environment.GetEnvironmentVariable("KENSEI_EDITOR_SQL")??throw new ArgumentException("No se detectó la conexión local.");
 var company=SistemaContable.Api.Services.Reportes.CarpetasReportes.Empresa(Path.Combine(root,"Reportes"),empresa)??throw new ArgumentException("Empresa sin carpeta.");
 if(!Path.GetDirectoryName(file)!.StartsWith(company+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||Path.GetExtension(file)!=".frx")throw new ArgumentException("Archivo fuera de la carpeta de la empresa.");
 var options=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options;
 await using var db=new ApplicationDbContext(options);
 var nombreEmpresa=await db.Empresas.AsNoTracking().Where(x=>x.Id==empresa&&x.Activa).Select(x=>x.Nombre).SingleOrDefaultAsync()??throw new ArgumentException("Empresa inactiva o inexistente en SQL.");
 var xml=XDocument.Load(file);var dictionary=xml.Root!.Element("Dictionary")??throw new ArgumentException("Formato sin diccionario.");
 void Param(string name,string value){var p=dictionary.Elements("Parameter").FirstOrDefault(x=>(string?)x.Attribute("Name")==name);if(p==null){p=new XElement("Parameter",new XAttribute("Name",name),new XAttribute("DataType","System.String"));dictionary.Add(p);}p.SetAttributeValue("AsString",value);}
 Param("Empresa",nombreEmpresa);Param("EmpresaId",empresa.ToString());
 var format=Path.GetFileNameWithoutExtension(file);var module=Path.GetFileName(Path.GetDirectoryName(file));
 var dataParams=new Dictionary<string,string>();DataTable? lines=null;
 var known=ReportesController.Catalogo.TryGetValue(format,out var entry)&&entry.Modulo==module;
 var consulta=module=="Consultas" && (format=="Agenda"||xml.Descendants("TextObject").Any(x=>((string?)x.Attribute("Text")??"").Contains("ConsultasPacientes.")));
 var encrypted=Crypter.EncryptString(connection);
 var catalogFile=Path.Combine(company,"Catalogo.json");JsonElement? custom=null;
 if(File.Exists(catalogFile)){using var catalog=JsonDocument.Parse(File.ReadAllText(catalogFile));foreach(var item in catalog.RootElement.EnumerateArray()){
     string Value(string lower,string upper)=>item.TryGetProperty(lower,out var v)?v.GetString()??"":item.TryGetProperty(upper,out v)?v.GetString()??"":"";
     if(Value("origen","Origen")=="Sql"&&Value("archivo","Archivo").Equals(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase)&&Value("modulo","Modulo").Replace("Clientes / proveedores","ClientesProveedores")==module){custom=item.Clone();break;}
 }}
 if(custom is {} configured){
  string Value(string lower,string upper)=>configured.TryGetProperty(lower,out var v)?v.GetString()??"":configured.TryGetProperty(upper,out v)?v.GetString()??"":"";
  var sourceName=Value("fuente","Fuente");var sql=Value("sql","Sql");var definitions=configured.TryGetProperty("filtros",out var defs)&&defs.ValueKind==JsonValueKind.Array?JsonSerializer.Deserialize<SistemaContable.Api.Services.Reportes.ParametroReporte[]>(defs.GetRawText(),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??[]:Array.Empty<SistemaContable.Api.Services.Reportes.ParametroReporte>();sql=SistemaContable.Api.Services.Reportes.ReportesSql.Analizar(sql,definitions,SistemaContable.Api.Services.Reportes.ReportesSql.Esquema(db)).Sql;
  var source=dictionary.Descendants("TableDataSource").FirstOrDefault(x=>(string?)x.Attribute("Name")==sourceName||(string?)x.Attribute("Alias")==sourceName)??throw new ArgumentException("El formato no contiene la fuente configurada: "+sourceName);
  source.Remove();source.Attribute("ReferenceName")?.Remove();source.Attribute("TableData")?.Remove();source.SetAttributeValue("StoreData","false");source.SetAttributeValue("SelectCommand",sql);source.Elements("CommandParameter").Remove();
  var c=dictionary.Elements("MsSqlDataConnection").FirstOrDefault();if(c==null){c=new XElement("MsSqlDataConnection",new XAttribute("Name","ConexionKensei"));dictionary.AddFirst(c);}c.SetAttributeValue("ConnectionString",encrypted);c.Attribute("ConnectionStringExpression")?.Remove();c.Add(source);
  source.Add(new XElement("CommandParameter",new XAttribute("Name","EmpresaId"),new XAttribute("DataType","14"),new XAttribute("Expression","[EmpresaId]"),new XAttribute("DefaultValue",empresa.ToString())));source.Add(new XElement("CommandParameter",new XAttribute("Name","__Cotizaciones"),new XAttribute("DataType","2"),new XAttribute("DefaultValue","True")));
  if(configured.TryGetProperty("filtros",out var filtros)||configured.TryGetProperty("Filtros",out filtros))if(filtros.ValueKind==JsonValueKind.Array)foreach(var f in filtros.EnumerateArray()){
   string Field(string lower,string upper)=>f.TryGetProperty(lower,out var v)?v.GetString()??"":f.TryGetProperty(upper,out v)?v.GetString()??"":"";
   var parameter=Field("nombre","Nombre");var value=Field("predeterminado","Predeterminado");Console.Write(Field("etiqueta","Etiqueta")+" para Preview (Enter="+value+"): ");var entered=Console.ReadLine();if(!string.IsNullOrEmpty(entered))value=entered;Param(parameter,value);
   var type=Field("tipo","Tipo") switch{"Fecha"=>"31","Numero"=>"5","Id"=>"14","Booleano"=>"2",_=>"12"};
   source.Add(new XElement("CommandParameter",new XAttribute("Name",parameter),new XAttribute("DataType",type),new XAttribute("Expression","String.IsNullOrEmpty(["+parameter+"]) ? (object)System.DBNull.Value : (object)["+parameter+"]"),new XAttribute("DefaultValue",value)));
  }
  Param("TituloReporte",Value("nombre","Nombre"));Console.WriteLine("Consulta del catálogo conectada. Preview utilizará el SELECT registrado y los parámetros elegidos.");
 }else if(consulta){
  // One source name serves SQL preview in the designer and server-registered data in KENSEI.
  foreach(var s in dictionary.Descendants("TableDataSource").Where(x=>new[]{"ConsultasPacientes","ConsultasVistaPrevia"}.Contains((string?)x.Attribute("Name"))||new[]{"ConsultasPacientes","ConsultasVistaPrevia"}.Contains((string?)x.Attribute("Alias"))).ToList())s.Remove();
  var c=dictionary.Elements("MsSqlDataConnection").FirstOrDefault();if(c==null){c=new XElement("MsSqlDataConnection",new XAttribute("Name","ConexionKensei"));dictionary.AddFirst(c);}c.SetAttributeValue("ConnectionString",encrypted);c.Attribute("ConnectionStringExpression")?.Remove();
  const string sql="SELECT p.Nombre AS Paciente, q.Fecha AS FechaConsulta, q.Profesional, q.Motivo FROM dbo.PacientesConsulta p INNER JOIN dbo.ConsultasAgenda q ON q.PacienteId=p.Id AND q.EmpresaId=p.EmpresaId WHERE p.EmpresaId=@EmpresaId ORDER BY q.Fecha DESC,p.Nombre,q.Id";
  var table=new XElement("TableDataSource",new XAttribute("Name","ConsultasPacientes"),new XAttribute("Alias","ConsultasPacientes"),new XAttribute("DataType","System.Int32"),new XAttribute("Enabled","true"),new XAttribute("SelectCommand",sql));
  foreach(var (name,type) in new[]{("Paciente","System.String"),("FechaConsulta","System.DateTime"),("Profesional","System.String"),("Motivo","System.String")})table.Add(new XElement("Column",new XAttribute("Name",name),new XAttribute("DataType",type)));
  table.Add(new XElement("CommandParameter",new XAttribute("Name","EmpresaId"),new XAttribute("DataType","14"),new XAttribute("Expression","[EmpresaId]"),new XAttribute("DefaultValue",empresa.ToString())));c.Add(table);
  foreach(var t in xml.Descendants("TextObject")){var text=(string?)t.Attribute("Text");if(text!=null)t.SetAttributeValue("Text",text.Replace("ConsultasVistaPrevia.","ConsultasPacientes."));}
  foreach(var b in xml.Descendants("DataBand"))b.SetAttributeValue("DataSource","ConsultasPacientes");
  Param("TituloReporte","Reporte de consultas médicas");Console.WriteLine("Conexión SQL lista. Preview consultará los datos de esta empresa.");
 }else if(known){
  Guid? id=null,articulo=null,cuenta=null;DateOnly? desde=null,hasta=null;
  if(format is "LibroDiario" or "LibroMayor" or "BalanceComprobacion" or "BalanceGeneral" or "EstadoResultados" or "ResumenVentas" or "ResumenCompras" or "Kardex"){
   var hoy=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));desde=Fecha("Desde",new(hoy.Year,hoy.Month,1));hasta=Fecha("Hasta",hoy);if(desde>hasta)throw new ArgumentException("Fechas invertidas.");
   if(format=="LibroMayor")cuenta=await Elegir(db,"CuentasContables",empresa,"Codigo + ' - ' + Nombre");
   if(format=="Kardex")articulo=await Elegir(db,"Articulos",empresa,"Codigo + ' - ' + Nombre");
  }else{
   var (table,label,filter)=format switch{
    "ReciboEducacion"=>("EduPagos","Numero",""),"EstadoCuentaEducacion" or "SolvenciaEducacion"=>("EduEstudiantes","Codigo + ' - ' + Nombre",""),
    "Cotizacion"=>("DocumentosVenta","Numero"," AND Tipo='Cotizacion'"),"OrdenVenta"=>("DocumentosVenta","Numero"," AND Tipo='Orden'"),
    "FacturaVenta"=>("PreparacionesFacturaVenta","Numero",""),"EntregaVenta"=>("EntregasVenta","Numero",""),"NotaCreditoVenta"=>("NotasCreditoVenta","Numero",""),
    "ReciboCobro"=>("CobrosVenta","Referencia",""),"ReciboAnticipoCliente"=>("AnticiposCliente","Numero"," AND Metodo<>'SaldoFavor'"),"SaldoFavorCliente"=>("AnticiposCliente","Numero"," AND Metodo='SaldoFavor'"),
    "LiquidacionTarjetas"=>("LiquidacionesTarjeta","Numero",""),"PagoProveedor"=>("PagosProveedor","Referencia",""),"ChequeProveedor"=>("PagosProveedor","Referencia"," AND Metodo='Cheque'"),"OrdenProduccion"=>("OrdenesProduccion","Numero",""),_=>throw new ArgumentException("Formato no reconocido")};
   id=await Elegir(db,table,empresa,label,filter);
  }
  var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Reportes:Directorio",Path.Combine(root,"Reportes")}}).Build();
  var services=new ServiceCollection();services.AddLogging();services.AddSingleton<IConfiguration>(config);services.AddDbContext<ApplicationDbContext>(o=>o.UseSqlServer(connection));services.AddApplicationServices();await using var provider=services.BuildServiceProvider();
  var ctrl=new ReportesController(db,config){ControllerContext=new ControllerContext{HttpContext=new DefaultHttpContext{RequestServices=provider}}};
  var data=await ctrl.Datos(empresa,format,id,desde,hasta,articulo,null,cuenta,"Dia",CancellationToken.None);dataParams=data.Parametros;
  var source=dictionary.Elements("TableDataSource").SingleOrDefault(x=>(string?)x.Attribute("Name")=="Lineas");
  if(source!=null){lines=new DataTable("Lineas");foreach(var col in source.Elements("Column"))lines.Columns.Add((string)col.Attribute("Name")!,Type.GetType((string)col.Attribute("DataType")!)??typeof(string));
   foreach(var values in data.Lineas){var row=lines.NewRow();foreach(DataColumn col in lines.Columns)if(values.TryGetValue(col.ColumnName,out var value)&&value!=null)row[col]=Convert.ChangeType(value,col.DataType,CultureInfo.InvariantCulture);lines.Rows.Add(row);}Embed(source,lines);
  }
  Console.WriteLine("Datos reales preparados para Preview. Se actualizarán al volver a abrir desde Editar-Reporte.");
 }else if(module=="Recursos Humanos"&&format=="BoletaPago"){
  var nominaId=await Elegir(db,"RhNominas",empresa,"Nombre+' - '+CONVERT(varchar(10),Hasta,103)"," AND Estado='Pagada'");
  var detalleId=await Elegir(db,"RhNominaDetalles",empresa,"NombreEmpleado"," AND NominaId='"+nominaId+"'");
  var n=await db.Set<SistemaContable.Api.Models.Entities.RhNomina>().AsNoTracking().SingleAsync(x=>x.Id==nominaId&&x.EmpresaId==empresa);
  var detalle=await db.Set<SistemaContable.Api.Models.Entities.RhNominaDetalle>().AsNoTracking().SingleAsync(x=>x.Id==detalleId&&x.EmpresaId==empresa);
  var empleado=await db.Set<SistemaContable.Api.Models.Entities.RhEmpleado>().AsNoTracking().SingleAsync(x=>x.Id==detalle.EmpleadoId&&x.EmpresaId==empresa);
  var compania=await db.Empresas.AsNoTracking().SingleAsync(x=>x.Id==empresa);var data=RhController.FormatoBoleta(compania,n,detalle,empleado);dataParams=data.Parametros;
  var source=dictionary.Elements("TableDataSource").Single(x=>(string?)x.Attribute("Name")=="Lineas");lines=new DataTable("Lineas");foreach(var col in source.Elements("Column"))lines.Columns.Add((string)col.Attribute("Name")!,Type.GetType((string)col.Attribute("DataType")!)??typeof(string));
  foreach(var values in data.Lineas){var row=lines.NewRow();foreach(DataColumn col in lines.Columns)if(values.TryGetValue(col.ColumnName,out var value)&&value!=null)row[col]=Convert.ChangeType(value,col.DataType,CultureInfo.InvariantCulture);lines.Rows.Add(row);}Embed(source,lines);
  Console.WriteLine("Boleta preparada con el empleado y nómina pagada elegidos. Vuelve a abrir desde Editar-Reporte para actualizar datos.");
 }else if(module=="Consultas"&&(format=="Recetario"||format=="TratamientoTermico")){
  var id=await Elegir(db,"ConsultasAgenda",empresa,"CONVERT(varchar(10),Fecha,103)+' - '+Profesional");
  var q=await db.ConsultasAgenda.AsNoTracking().SingleAsync(x=>x.Id==id&&x.EmpresaId==empresa);var p=await db.PacientesConsulta.AsNoTracking().SingleAsync(x=>x.Id==q.PacienteId&&x.EmpresaId==empresa);
  dataParams=new(){{"Empresa",nombreEmpresa},{"Paciente",p.Nombre},{"Responsable",p.Responsable},{"Fecha",q.Fecha.ToString("dd/MM/yyyy")},{"Profesional",q.Profesional},{"Indicaciones",q.Indicaciones},{"Recetario",q.Recetario},{"Graduacion",q.Graduacion},{"Firmante",q.FirmanteNombre},{"Colegiado",q.FirmanteColegiado}};
  foreach(var (name,url) in new[]{("Firma",q.FirmaImagen),("Sello",q.SelloImagen)})if(xml.Descendants("PictureObject").FirstOrDefault(x=>(string?)x.Attribute("Name")==name) is {} pic)pic.SetAttributeValue("Image",string.IsNullOrEmpty(url)?"":url[(url.IndexOf(',')+1)..]);
  Console.WriteLine("Recetario preparado con los datos de la consulta elegida.");
 }else{
  // New/custom reports retain their own SQL; only the local Windows connection is prepared.
  var connections=dictionary.Elements("MsSqlDataConnection").ToList();
  if(connections.Count==0){var c=new XElement("MsSqlDataConnection",new XAttribute("Name","ConexionKensei"));dictionary.AddFirst(c);connections.Add(c);}
  foreach(var c in connections){c.SetAttributeValue("ConnectionString",encrypted);c.Attribute("ConnectionStringExpression")?.Remove();}
  Console.WriteLine("Conexión Windows preparada. Agrega tu consulta en Data → Add Data Source y vincúlala a la banda Data. Usa EmpresaId para filtrar la empresa.");
 }
 foreach(var pair in dataParams)Param(pair.Key,pair.Value);

 var logo=await db.ImagenesEmpresa.AsNoTracking().Where(x=>x.EmpresaId==empresa).Select(x=>x.DataUrl).SingleOrDefaultAsync();
 if(!string.IsNullOrEmpty(logo)&&xml.Descendants("PictureObject").FirstOrDefault(x=>(string?)x.Attribute("Name")=="Logo") is {} picture)picture.SetAttributeValue("Image",logo[(logo.IndexOf(',')+1)..]);
 var temp=file+".editor-"+Guid.NewGuid().ToString("N")+".tmp";try{xml.Save(temp);File.Move(temp,file,true);}finally{if(File.Exists(temp))File.Delete(temp);}
}
static DateOnly Fecha(string label,DateOnly fallback){Console.Write($"{label} (aaaa-mm-dd), Enter={fallback:yyyy-MM-dd}: ");var s=Console.ReadLine();return string.IsNullOrWhiteSpace(s)?fallback:DateOnly.ParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture);}
static async Task<Guid> Elegir(ApplicationDbContext db,string table,Guid empresa,string label,string filter=""){
 // Identifiers and fragments originate exclusively from the hard-coded mappings above.
 await db.Database.OpenConnectionAsync();using var cmd=db.Database.GetDbConnection().CreateCommand();cmd.CommandText=$"SELECT TOP(50) Id, {label} FROM dbo.[{table}] WHERE EmpresaId=@empresa{filter} ORDER BY CreatedAtUtc DESC";var p=cmd.CreateParameter();p.ParameterName="@empresa";p.Value=empresa;cmd.Parameters.Add(p);
 var choices=new List<Guid>();await using(var reader=await cmd.ExecuteReaderAsync()){while(await reader.ReadAsync()){choices.Add(reader.GetGuid(0));Console.WriteLine($"{choices.Count}. {reader.GetValue(1)}");}}
 if(choices.Count==0)throw new ArgumentException("No hay registros para este reporte en la empresa elegida. Puedes abrirlo sin datos con -SoloDiseno.");
 if(choices.Count==1)return choices[0];Console.Write("Registro para la vista previa (últimos 50): ");if(!int.TryParse(Console.ReadLine(),out var n)||n<1||n>choices.Count)throw new ArgumentException("Selección inválida.");return choices[n-1];
}
static void Embed(XElement source,DataTable table){var ds=new DataSet("NewDataSet");ds.Tables.Add(table);using var writer=new MemoryStream();ds.WriteXml(writer,XmlWriteMode.WriteSchema);source.Attribute("ReferenceName")?.Remove();source.SetAttributeValue("StoreData","true");source.SetAttributeValue("TableData",Convert.ToBase64String(writer.ToArray()));}
