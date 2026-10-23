using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SistemaContable.Api.Services;

public sealed record ArchivoRespaldo(string Ruta,long Bytes,string Sha256);
public sealed record ManifestRespaldo(int Esquema,DateTimeOffset FechaUtc,string Version,List<ArchivoRespaldo> Archivos);
public sealed record ResumenRespaldo(string Id,DateTimeOffset FechaUtc,long Bytes);
public sealed class RespaldosService(string conexion,string reportes,string destino){
    static readonly SemaphoreSlim Gate=new(1,1);
    static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    public string Ruta(string id){
        if(!Regex.IsMatch(id??"",@"^KENSEI_\d{8}_\d{6}_[a-f0-9]{8}\.zip$"))throw new ArgumentException("Identificador de respaldo inválido.");
        var ruta=Path.Combine(Path.GetFullPath(destino),id!);
        if(File.Exists(ruta)&&(File.GetAttributes(ruta)&FileAttributes.ReparsePoint)!=0)throw new ArgumentException("No se permiten enlaces en los respaldos.");return ruta;
    }
    public List<ResumenRespaldo> Listar(){
        if(!Directory.Exists(destino))return [];
        return Directory.EnumerateFiles(destino,"KENSEI_*.zip").Select(p=>new FileInfo(p)).Where(f=>Regex.IsMatch(f.Name,@"^KENSEI_\d{8}_\d{6}_[a-f0-9]{8}\.zip$")&&!f.Attributes.HasFlag(FileAttributes.ReparsePoint)).OrderByDescending(f=>f.CreationTimeUtc).Take(100).Select(f=>new ResumenRespaldo(f.Name,f.CreationTimeUtc,f.Length)).ToList();
    }
    public async Task<ResumenRespaldo> Crear(CancellationToken ct){
        if(!await Gate.WaitAsync(0,ct))throw new InvalidOperationException("Ya se está creando un respaldo. Espera a que termine.");
        var id="KENSEI_"+DateTime.UtcNow.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N")[..8]+".zip";
        var temp=Path.Combine(Path.GetFullPath(destino),"trabajo_"+Guid.NewGuid().ToString("N"));
        try{
            Directory.CreateDirectory(temp);
            var bak=Path.Combine(temp,"BaseDatos.bak");
            var builder=new SqlConnectionStringBuilder(conexion);var db=builder.InitialCatalog;
            if(string.IsNullOrWhiteSpace(db)||new[]{"master","model","msdb","tempdb"}.Contains(db,StringComparer.OrdinalIgnoreCase))throw new ArgumentException("Selecciona una base de datos de KENSEI.");
            builder.InitialCatalog="master";await using var sql=new SqlConnection(builder.ConnectionString);await sql.OpenAsync(ct);
            await Ejecutar(sql,$"BACKUP DATABASE {Ident(db)} TO DISK=@archivo WITH COPY_ONLY, INIT, CHECKSUM",bak,ct);
            await Ejecutar(sql,"RESTORE VERIFYONLY FROM DISK=@archivo WITH CHECKSUM",bak,ct);
            var manifest=new ManifestRespaldo(1,DateTimeOffset.UtcNow,typeof(RespaldosService).Assembly.GetName().Version?.ToString()??"Desconocida",[]);
            var zipTemp=Path.Combine(temp,"paquete.zip");
            using(var archive=ZipFile.Open(zipTemp,ZipArchiveMode.Create)){
                await Agregar(archive,bak,"BaseDatos.bak",manifest,ct);
                // Capture formats and catalog metadata without following links or including old backups.
                if(!Directory.Exists(reportes))throw new ArgumentException("No se encuentra la carpeta de reportes.");
                var opciones=new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,IgnoreInaccessible=false};
                foreach(var f in Directory.EnumerateFiles(reportes,"*",opciones)){
                    var relativa=Path.GetRelativePath(reportes,f).Replace('\\','/');
                    if(relativa.Split('/').Any(s=>s.Equals("Respaldos",StringComparison.OrdinalIgnoreCase))||!new[]{".frx",".json"}.Contains(Path.GetExtension(f),StringComparer.OrdinalIgnoreCase))continue;
                    await Agregar(archive,f,"Reportes/"+relativa,manifest,ct);
                }
                var entry=archive.CreateEntry("Manifest.json");await using var output=entry.Open();await JsonSerializer.SerializeAsync(output,manifest,Json,ct);
            }
            await VerificarArchivo(zipTemp,ct);
            var final=Ruta(id);File.Move(zipTemp,final);return new(id,manifest.FechaUtc,new FileInfo(final).Length);
        }finally{try{if(Directory.Exists(temp))Directory.Delete(temp,true);}finally{Gate.Release();}}
    }
    static async Task Agregar(ZipArchive archive,string ruta,string nombre,ManifestRespaldo manifest,CancellationToken ct){
        var entry=archive.CreateEntry(nombre,CompressionLevel.Fastest);await using var source=new FileStream(ruta,FileMode.Open,FileAccess.Read,FileShare.Read);await using(var output=entry.Open())await source.CopyToAsync(output,ct);source.Position=0;var sha=Convert.ToHexString(await SHA256.HashDataAsync(source,ct));manifest.Archivos.Add(new(nombre,source.Length,sha));
    }
    static bool NombreSeguro(string ruta)=>!string.IsNullOrWhiteSpace(ruta)&&!ruta.Contains('\\')&&!ruta.Contains(':')&&!ruta.StartsWith('/')&&ruta.Split('/').All(p=>p.Length>0&&p!="."&&p!="..");
    public static async Task<ManifestRespaldo> VerificarArchivo(string ruta,CancellationToken ct){
        using var archive=ZipFile.OpenRead(ruta);
        if(archive.Entries.Count>20000||archive.Entries.Select(e=>e.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=archive.Entries.Count)throw new ArgumentException("El paquete contiene archivos repetidos o demasiados archivos.");
        var meta=archive.GetEntry("Manifest.json")??throw new ArgumentException("Falta el manifiesto de respaldo.");if(meta.Length>5000000)throw new ArgumentException("Manifiesto demasiado grande.");
        await using var input=meta.Open();var manifest=await JsonSerializer.DeserializeAsync<ManifestRespaldo>(input,Json,ct)??throw new ArgumentException("Manifiesto inválido.");
        if(manifest.Esquema!=1||manifest.Archivos==null||manifest.Archivos.Count+1!=archive.Entries.Count||manifest.Archivos.Select(f=>f.Ruta).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=manifest.Archivos.Count||!manifest.Archivos.Any(f=>f.Ruta=="BaseDatos.bak"))throw new ArgumentException("El contenido del respaldo no coincide con su manifiesto.");
        long total=0;
        foreach(var file in manifest.Archivos){
            if(!NombreSeguro(file.Ruta)||(file.Ruta!="BaseDatos.bak"&&!file.Ruta.StartsWith("Reportes/",StringComparison.Ordinal))||file.Bytes<0||(total+=file.Bytes)>20L*1024*1024*1024)throw new ArgumentException("Contenido de respaldo no permitido.");
            var entry=archive.GetEntry(file.Ruta)??throw new ArgumentException("Falta un archivo del respaldo.");if(entry.Length!=file.Bytes)throw new ArgumentException("Un archivo del respaldo está incompleto.");
            await using var content=entry.Open();var hash=Convert.ToHexString(await SHA256.HashDataAsync(content,ct));if(hash!=file.Sha256)throw new ArgumentException("La integridad del respaldo no es válida.");
        }
        return manifest;
    }
    public async Task<string> RecuperarCopia(string paquete,string nuevaBase,string carpeta,CancellationToken ct){
        if(!Regex.IsMatch(nuevaBase,@"^KENSEI_Recuperacion_[A-Za-z0-9_]{1,70}$"))throw new ArgumentException("La nueva base debe comenzar con KENSEI_Recuperacion_ y contener solo letras, números y guiones bajos.");
        var manifest=await VerificarArchivo(paquete,ct);carpeta=Path.GetFullPath(carpeta);
        if(Directory.Exists(carpeta)||File.Exists(carpeta))throw new ArgumentException("Usa una carpeta nueva para la recuperación.");
        var builder=new SqlConnectionStringBuilder(conexion){InitialCatalog="master"};await using var sql=new SqlConnection(builder.ConnectionString);await sql.OpenAsync(ct);
        await using(var exists=sql.CreateCommand()){exists.CommandText="SELECT DB_ID(@nombre)";exists.Parameters.AddWithValue("@nombre",nuevaBase);if(await exists.ExecuteScalarAsync(ct) is not DBNull)throw new ArgumentException("La base de recuperación ya existe. No se sobrescribió.");}
        Directory.CreateDirectory(carpeta);ZipFile.ExtractToDirectory(paquete,carpeta);var bak=Path.Combine(carpeta,"BaseDatos.bak");
        await Ejecutar(sql,"RESTORE VERIFYONLY FROM DISK=@archivo WITH CHECKSUM",bak,ct);
        var moves=new List<string>();await using(var cmd=sql.CreateCommand()){
            cmd.CommandText="RESTORE FILELISTONLY FROM DISK=@archivo";cmd.Parameters.AddWithValue("@archivo",bak);await using var reader=await cmd.ExecuteReaderAsync(ct);var i=0;
            while(await reader.ReadAsync(ct)){var type=reader["Type"].ToString();if(type is not("D" or "L"))throw new ArgumentException("Este respaldo necesita una recuperación especializada.");var file=Path.Combine(carpeta,"SQL_"+(i++)+(type=="L"?".ldf":".mdf"));moves.Add("MOVE "+Literal(reader["LogicalName"].ToString()!)+" TO "+Literal(file));}
        }
        await Ejecutar(sql,$"RESTORE DATABASE {Ident(nuevaBase)} FROM DISK=@archivo WITH "+string.Join(", ",moves)+", CHECKSUM, RECOVERY",bak,ct);
        await using(var check=sql.CreateCommand()){check.CommandTimeout=600;check.CommandText=$"DBCC CHECKDB ({Ident(nuevaBase)}) WITH NO_INFOMSGS, ALL_ERRORMSGS";await check.ExecuteNonQueryAsync(ct);}
        await File.WriteAllTextAsync(Path.Combine(carpeta,"Recuperacion.txt"),$"Copia recuperada y comprobada: {nuevaBase}\nRespaldo: {manifest.FechaUtc:O}\nReportes: carpeta Reportes. La base activa no fue reemplazada.\n",ct);
        return nuevaBase;
    }
    static string Ident(string value)=>"["+value.Replace("]","]]")+"]";
    static string Literal(string value)=>"N'"+value.Replace("'","''")+"'";
    static async Task Ejecutar(SqlConnection sql,string text,string archivo,CancellationToken ct){await using var cmd=sql.CreateCommand();cmd.CommandTimeout=600;cmd.CommandText=text;cmd.Parameters.AddWithValue("@archivo",archivo);await cmd.ExecuteNonQueryAsync(ct);}
}
