using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.SqlServer.TransactSql.ScriptDom;
using SistemaContable.Api.Data;

namespace SistemaContable.Api.Services.Reportes;
public sealed record ParametroReporte(string Nombre,string Etiqueta,string Tipo="Texto",bool Obligatorio=false,string? Predeterminado=null);
public sealed record TablaReporte(string Nombre,string Permiso,string[] Columnas);
public sealed record PlanReporte(string Sql,string[] Permisos,string[] Tablas);

public static class ReportesSql
{
    // Only business tables with direct EmpresaId ownership. Security, mail and settings tables are excluded.
    static readonly Dictionary<string,string> Accesos=new(StringComparer.OrdinalIgnoreCase){
        ["PacientesConsulta"]="consultas.ver",["ConsultasAgenda"]="consultas.ver",["EventosAgenda"]="agenda.ver",
        ["Clientes"]="ventas.clientes.ver",["Proveedores"]="compras.proveedores.ver",
        ["DocumentosVenta"]="ventas.ordenes.ver",["PreparacionesFacturaVenta"]="ventas.ordenes.ver",["EntregasVenta"]="ventas.ordenes.ver",
        ["CuentasCobrarVenta"]="ventas.cobros.ver",["CobrosVenta"]="ventas.cobros.ver",["AnticiposCliente"]="ventas.cobros.ver",["NotasCreditoVenta"]="ventas.cobros.ver",["LiquidacionesTarjeta"]="ventas.tarjetas.ver",
        ["FacturasCompra"]="compras.facturas.ver",["PagosProveedor"]="compras.pagos.ver",
        ["Articulos"]="inventario.catalogo.ver",["Bodegas"]="inventario.catalogo.ver",["UnidadesMedida"]="inventario.catalogo.ver",
        ["MovimientosInventario"]="inventario.movimientos.ver",["ExistenciasInventario"]="inventario.movimientos.ver",
        ["RecetasProduccion"]="produccion.ver",["OrdenesProduccion"]="produccion.ver",
        ["DetallesAsiento"]="contabilidad.asientos.ver",["CuentasContables"]="contabilidad.cuentas.ver",["AsientosContables"]="contabilidad.asientos.ver",["PeriodosContables"]="contabilidad.periodos.ver",
        ["EduEstudiantes"]="educacion.ver",["EduCarreras"]="educacion.ver",["EduPeriodos"]="educacion.ver",["EduCargos"]="educacion.ver",["EduPagos"]="educacion.ver",
        ["RhDepartamentos"]="rh.organizacion.ver",["RhPuestos"]="rh.organizacion.ver",["RhEmpleados"]="rh.empleados.ver",["RhContratos"]="rh.contratos.ver",["RhSolicitudes"]="rh.solicitudes.ver",["RhVacacionesMovimientos"]="rh.solicitudes.ver",["RhAsistencias"]="rh.asistencia.ver",["RhVacantes"]="rh.reclutamiento.ver",["RhCandidatos"]="rh.reclutamiento.ver",["RhDesarrollos"]="rh.desarrollo.ver",["RhNominas"]="rh.nomina.ver",["RhNominaDetalles"]="rh.nomina.ver",
        ["EmpleadosActivos"]="contabilidad.activos.ver",["ActivosFijos"]="contabilidad.activos.ver"
    };
    static readonly HashSet<string> Ocultas=new(StringComparer.OrdinalIgnoreCase){"ParametrosJson","FirmaImagen","SelloImagen","Huella","AuditoriaJson","PasswordHash","Diagnostico","PesoKg","EstaturaCm"};
    public static bool NombreValido(string? nombre)=>nombre!=null&&Regex.IsMatch(nombre,"^[A-Za-z][A-Za-z0-9_]{0,63}$");
    public static TablaReporte[] Esquema(ApplicationDbContext db)=>db.Model.GetEntityTypes()
        .Where(e=>e.GetTableName() is {} t&&Accesos.ContainsKey(t)&&(e.FindProperty("EmpresaId")!=null||e.GetTableName()=="DetallesAsiento"))
        .Select(e=>new TablaReporte(e.GetTableName()!,Accesos[e.GetTableName()!],e.GetProperties().Where(p=>!Ocultas.Contains(p.Name)).Select(p=>p.GetColumnName()).ToArray())).OrderBy(t=>t.Nombre).ToArray();
    public static void ValidarParametros(ParametroReporte[] parametros){
        if(parametros.Length>15||parametros.Select(p=>p.Nombre).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=parametros.Length)throw new ArgumentException("Usa hasta 15 parámetros con nombres únicos.");
        foreach(var p in parametros)if(!NombreValido(p.Nombre)||p.Nombre.Equals("EmpresaId",StringComparison.OrdinalIgnoreCase)||p.Tipo is not("Texto" or "Fecha" or "Numero" or "Id" or "Booleano")||string.IsNullOrWhiteSpace(p.Etiqueta)||p.Etiqueta.Length>80)throw new ArgumentException("Revisa los nombres y tipos de parámetros. EmpresaId se proporciona automáticamente.");
    }
    public static PlanReporte Analizar(string sql,ParametroReporte[] parametros,TablaReporte[] esquema){
        ValidarParametros(parametros);
        if(string.IsNullOrWhiteSpace(sql)||sql.Length>20000)throw new ArgumentException("Escribe un SELECT de hasta 20 000 caracteres.");
        var parser=new TSql160Parser(true);var tree=parser.Parse(new StringReader(sql),out var errors);
        if(errors.Count>0)throw new ArgumentException($"SQL inválido en línea {errors[0].Line}: {errors[0].Message}");
        if(tree is not TSqlScript script||script.Batches.Count!=1||script.Batches[0].Statements.Count!=1||script.Batches[0].Statements[0] is not SelectStatement select||select.Into!=null||select.WithCtesAndXmlNamespaces!=null||select.OptimizerHints.Count!=0)throw new ArgumentException("Se permite un solo SELECT, sin INTO, CTE, instrucciones adicionales ni hints.");
        var visitor=new Inspector(esquema,parametros);visitor.Inspeccionar(tree);
        if(visitor.Tablas.Count==0)throw new ArgumentException("La consulta debe utilizar al menos una tabla habilitada de la empresa.");
        var scoped=sql;
        foreach(var n in visitor.Referencias.OrderByDescending(x=>x.StartOffset)){
            var name=n.SchemaObject.BaseIdentifier.Value;var t=esquema.Single(x=>x.Nombre.Equals(name,StringComparison.OrdinalIgnoreCase));var alias=n.Alias?.Value??name;
            var columns=string.Join(",",t.Columnas.Select(Quote));
            var permissionsFilter=t.Nombre=="DocumentosVenta"?" AND (Tipo<>'Cotizacion' OR @__Cotizaciones=1)":"";
            var owner=t.Nombre=="DetallesAsiento"?"AsientoContableId IN (SELECT Id FROM dbo.AsientosContables WHERE EmpresaId=@EmpresaId)":"EmpresaId=@EmpresaId";
            var replacement=$"(SELECT {columns} FROM dbo.{Quote(t.Nombre)} WHERE {owner}{permissionsFilter}) AS {Quote(alias)}";
            scoped=scoped.Remove(n.StartOffset,n.FragmentLength).Insert(n.StartOffset,replacement);
        }
        return new(scoped,visitor.Tablas.Select(t=>t.Permiso).Distinct().ToArray(),visitor.Tablas.Select(t=>t.Nombre).Distinct().ToArray());
    }
    static string Quote(string name)=>"["+name.Replace("]","]]")+"]";
    sealed class Inspector(TablaReporte[] esquema,ParametroReporte[] parametros){
        public void Inspeccionar(TSqlFragment root){
            var pending=new Stack<TSqlFragment>();pending.Push(root);var seen=new HashSet<TSqlFragment>(ReferenceEqualityComparer.Instance);
            while(pending.Count>0){var node=pending.Pop();if(!seen.Add(node))continue;Visit(node);
                if(node is NamedTableReference table)ExplicitVisit(table);if(node is FunctionCall function)ExplicitVisit(function);if(node is VariableReference variable)ExplicitVisit(variable);
                foreach(var property in node.GetType().GetProperties(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public)){
                    if(property.GetIndexParameters().Length!=0)continue;
                    if(typeof(TSqlFragment).IsAssignableFrom(property.PropertyType)){if(property.GetValue(node) is TSqlFragment child)pending.Push(child);}
                    else if(property.PropertyType!=typeof(string)&&typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType)&&property.GetValue(node) is System.Collections.IEnumerable list)foreach(var item in list)if(item is TSqlFragment fragment)pending.Push(fragment);
                }
            }
        }
        public List<NamedTableReference> Referencias{get;}=new();public List<TablaReporte> Tablas{get;}=new();
        static readonly HashSet<string> Funciones=new(StringComparer.OrdinalIgnoreCase){"COUNT","COUNT_BIG","SUM","AVG","MIN","MAX","ABS","ROUND","CEILING","FLOOR","ISNULL","COALESCE","NULLIF","CONCAT","CONCAT_WS","UPPER","LOWER","LTRIM","RTRIM","TRIM","LEN","LEFT","RIGHT","SUBSTRING","REPLACE","YEAR","MONTH","DAY","DATEPART","DATEDIFF","DATEADD","DATEFROMPARTS","GETDATE","GETUTCDATE","SYSDATETIME","ROW_NUMBER","RANK","DENSE_RANK","STRING_AGG","JSON_VALUE"};
        public void Visit(TSqlFragment n){
            if(n is TableReference && n is not(NamedTableReference or QualifiedJoin or UnqualifiedJoin or QueryDerivedTable or JoinParenthesisTableReference))throw new ArgumentException("Utiliza tablas habilitadas, JOIN o subconsultas; no funciones ni fuentes externas en FROM.");
            if(n is SelectSetVariable or GlobalVariableExpression or NextValueForExpression or UserDataTypeReference or ParameterlessCall||n.GetType().Name is "OdbcFunctionCall" or "UserDefinedTypeCallTarget" or "ExpressionCallTarget")throw new ArgumentException("La consulta contiene una expresión no permitida.");

        }
        public void ExplicitVisit(NamedTableReference n){
            if(n.SchemaObject.Identifiers.Count>2||(n.SchemaObject.SchemaIdentifier!=null&&!n.SchemaObject.SchemaIdentifier.Value.Equals("dbo",StringComparison.OrdinalIgnoreCase))||n.TableHints.Count>0||n.TemporalClause!=null)throw new ArgumentException("Usa tablas dbo sin hints ni consultas temporales.");
            var t=esquema.SingleOrDefault(t=>t.Nombre.Equals(n.SchemaObject.BaseIdentifier.Value,StringComparison.OrdinalIgnoreCase))??throw new ArgumentException("Tabla no habilitada para reportes: "+n.SchemaObject.BaseIdentifier.Value);
            Referencias.Add(n);Tablas.Add(t);
        }
        public void ExplicitVisit(FunctionCall n){if(n.CallTarget!=null||!Funciones.Contains(n.FunctionName.Value))throw new ArgumentException("Función no habilitada: "+n.FunctionName.Value);}
        public void ExplicitVisit(VariableReference n){if(!n.Name.Equals("@EmpresaId",StringComparison.OrdinalIgnoreCase)&&!parametros.Any(p=>("@"+p.Nombre).Equals(n.Name,StringComparison.OrdinalIgnoreCase)))throw new ArgumentException("Parámetro no declarado: "+n.Name);}
    }
    public static async Task<DataTable> Consultar(ApplicationDbContext db,Guid empresa,PlanReporte plan,ParametroReporte[] parametros,Dictionary<string,string?> valores,string fuente,CancellationToken ct,bool cotizaciones=true,int limite=10000){
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(20));ct=timeout.Token;await db.Database.OpenConnectionAsync(ct);await using var command=db.Database.GetDbConnection().CreateCommand();command.CommandText=plan.Sql;command.CommandTimeout=20;
        void Add(string name,DbType type,object? value){var p=command.CreateParameter();p.ParameterName="@"+name;p.DbType=type;p.Value=value??DBNull.Value;command.Parameters.Add(p);}
        Add("EmpresaId",DbType.Guid,empresa);Add("__Cotizaciones",DbType.Boolean,cotizaciones);
        foreach(var p in parametros){valores.TryGetValue(p.Nombre,out var raw);raw??=p.Predeterminado;if(p.Obligatorio&&string.IsNullOrWhiteSpace(raw))throw new ArgumentException("Completa "+p.Etiqueta+".");
            object? value=null;var type=p.Tipo switch{"Fecha"=>DbType.Date,"Numero"=>DbType.Decimal,"Id"=>DbType.Guid,"Booleano"=>DbType.Boolean,_=>DbType.String};
            if(!string.IsNullOrEmpty(raw)){try{value=p.Tipo switch{"Fecha"=>DateOnly.ParseExact(raw,"yyyy-MM-dd",CultureInfo.InvariantCulture).ToDateTime(TimeOnly.MinValue),"Numero"=>decimal.Parse(raw,NumberStyles.Number,CultureInfo.InvariantCulture),"Id"=>Guid.Parse(raw),"Booleano"=>bool.Parse(raw),_=>raw.Length<=2000?raw:throw new FormatException()};}catch(Exception ex) when(ex is FormatException or OverflowException){throw new ArgumentException("Valor inválido para "+p.Etiqueta+".");}}
            Add(p.Nombre,type,value);
        }
        await using var reader=await command.ExecuteReaderAsync(ct);var table=new DataTable(fuente);
        for(int i=0;i<reader.FieldCount;i++){var name=reader.GetName(i);if(!NombreValido(name)||table.Columns.Contains(name))throw new ArgumentException("Cada columna debe tener un alias único, sin espacios ni caracteres especiales.");table.Columns.Add(name,reader.GetFieldType(i));}
        long bytes=0;while(await reader.ReadAsync(ct)){if(table.Rows.Count>=limite)throw new ArgumentException($"El reporte supera {limite} filas. Reduce el rango o agrega filtros.");var values=new object[reader.FieldCount];reader.GetValues(values);foreach(var value in values)bytes+=value is string text?text.Length*2L:value is byte[] bin?bin.Length:16;if(bytes>20000000)throw new ArgumentException("El resultado es demasiado voluminoso. Selecciona menos columnas o reduce el período.");table.Rows.Add(values);}
        return table;
    }
}

