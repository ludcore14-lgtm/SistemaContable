using System.Collections.Concurrent;
using System.Text.Json;
namespace SistemaContable.Api.Services.Rh;
public sealed record RhFeriadoExterno(DateOnly Date,string LocalName,string CountryCode,bool Global);
public sealed record RhFuenteCalendario(DateTimeOffset? ConsultadoUtc,bool Disponible,string Mensaje,IReadOnlyList<RhFeriadoExterno> Dias);
public static class RhCalendarioExterno{
 const string Fuente="https://date.nager.at/api/v3/PublicHolidays/";
 static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(8)};
 static readonly ConcurrentDictionary<int,RhFuenteCalendario> Cache=new();
 static readonly ConcurrentDictionary<int,SemaphoreSlim> Locks=new();
 public static async Task<RhFuenteCalendario> Consultar(int anio,CancellationToken ct){
  if(Cache.TryGetValue(anio,out var previo)&&previo.ConsultadoUtc>DateTimeOffset.UtcNow.AddHours(previo.Disponible?-24:-1))return previo;
  var gate=Locks.GetOrAdd(anio,_=>new(1));await gate.WaitAsync(ct);try{
   if(Cache.TryGetValue(anio,out previo)&&previo.ConsultadoUtc>DateTimeOffset.UtcNow.AddHours(previo.Disponible?-24:-1))return previo;
   try{using var response=await Http.GetAsync(Fuente+anio+"/GT",ct);response.EnsureSuccessStatusCode();var raw=await response.Content.ReadAsStringAsync(ct);if(raw.Length>1000000)throw new InvalidDataException();var filas=JsonSerializer.Deserialize<List<RhFeriadoExterno>>(raw,new JsonSerializerOptions(JsonSerializerDefaults.Web))??[];var validos=filas.Where(x=>x.CountryCode=="GT"&&x.Global&&x.Date.Year==anio&&!string.IsNullOrWhiteSpace(x.LocalName)).ToList();if(validos.Count<5)throw new InvalidDataException();var resultado=new RhFuenteCalendario(DateTimeOffset.UtcNow,true,"Consulta externa actualizada. Se conservan las reglas de Guatemala para traslados y medios días; las diferencias requieren revisión de RH.",validos);Cache[anio]=resultado;return resultado;
   }catch(Exception ex)when(ex is HttpRequestException or JsonException or InvalidDataException or OperationCanceledException && !ct.IsCancellationRequested){var resultado=new RhFuenteCalendario(DateTimeOffset.UtcNow,false,"Sin conexión con la referencia externa. El calendario nacional calculado y las excepciones locales siguen disponibles.",previo?.Dias??[]);Cache[anio]=resultado;return resultado;}
  }finally{gate.Release();}
 }
}
