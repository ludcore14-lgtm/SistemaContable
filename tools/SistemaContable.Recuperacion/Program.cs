using SistemaContable.Api.Services;
if(args.Length!=3){Console.WriteLine("Uso: Recuperacion <paquete.zip> <KENSEI_Recuperacion_nombre> <carpeta-nueva>");return 2;}
try{
 var cs=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")??throw new ArgumentException("No se configuró la conexión SQL local.");
 if(args[0]=="crear"){var backup=await new RespaldosService(cs,args[1],args[2]).Crear(CancellationToken.None);Console.WriteLine("Respaldo creado y verificado: "+backup.Id);return 0;}
 if(args[0]=="conteos"){
  await using var sql=new Microsoft.Data.SqlClient.SqlConnection(cs);await sql.OpenAsync();await using var cmd=sql.CreateCommand();cmd.CommandText="SELECT t.name,SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id=t.object_id AND p.index_id IN (0,1) WHERE t.is_ms_shipped=0 GROUP BY t.name ORDER BY t.name";var counts=new Dictionary<string,long>();await using var reader=await cmd.ExecuteReaderAsync();while(await reader.ReadAsync())counts[reader.GetString(0)]=reader.GetInt64(1);Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(counts));return 0;
 }
 if(args[0]=="esquema"){
  await using var sql=new Microsoft.Data.SqlClient.SqlConnection(cs);await sql.OpenAsync();
  await using var cmd=sql.CreateCommand();
  cmd.CommandText="SELECT s.name,t.name,c.name,ty.name,c.max_length,c.precision,c.scale,c.is_nullable,c.is_identity FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name,c.column_id";
  var rows=new List<string>();await using(var reader=await cmd.ExecuteReaderAsync()){while(await reader.ReadAsync())rows.Add(string.Join("|",Enumerable.Range(0,reader.FieldCount).Select(i=>Convert.ToString(reader[i],System.Globalization.CultureInfo.InvariantCulture))));}
  cmd.CommandText="IF OBJECT_ID(N'dbo.__EFMigrationsHistory') IS NOT NULL SELECT MigrationId,ProductVersion FROM dbo.__EFMigrationsHistory ORDER BY MigrationId";
  await using(var reader=await cmd.ExecuteReaderAsync()){while(await reader.ReadAsync())rows.Add(reader[0]+"|"+reader[1]);}
  var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join("\n",rows))));
  Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{ @base=sql.Database,huella=hash }));return 0;
 }
 var service=new RespaldosService(cs,"Reportes","Respaldos");
 Console.WriteLine("Comprobando paquete y recuperando en una base nueva. La base activa se conserva.");
 var nombre=await service.RecuperarCopia(Path.GetFullPath(args[0]),args[1],args[2],CancellationToken.None);
 Console.WriteLine("Recuperación comprobada: "+nombre);Console.WriteLine("Archivos recuperados: "+Path.GetFullPath(args[2]));return 0;
}catch(Exception){Console.Error.WriteLine("No se completó la recuperación. Comprueba que el paquete esté íntegro, que SQL esté iniciado y que la base y carpeta de destino sean nuevas. La base activa no se reemplazó. Conserva la carpeta de recuperación para revisión.");return 1;}
