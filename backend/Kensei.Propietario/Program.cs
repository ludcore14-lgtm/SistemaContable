using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;
try {
 var dato=JsonSerializer.Deserialize<Entrada>(Console.ReadLine()??"")??throw new Exception("Faltan datos.");
 if(dato.Usuario!="kensei"||dato.Password.Length<12||!IdentidadLocal.PasswordValida(dato.Password)||!dato.Password.Any(char.IsLower)||!dato.Password.Any(char.IsDigit))throw new Exception("La clave requiere 12 caracteres, mayúscula, minúscula, número y un símbolo.");
 var cs=Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")??throw new Exception("Falta la conexión local.");
 await using var db=new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(cs).Options);
 if((await db.Database.GetPendingMigrationsAsync()).Any())throw new Exception("Primero actualiza la instalación de Kensei.");
 await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
 await db.Database.ExecuteSqlRawAsync("DECLARE @r int;EXEC @r=sp_getapplock @Resource='Kensei.PropietarioInicial',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51001,'Configuracion ocupada.',1;");
 var propietario=await db.Usuarios.SingleOrDefaultAsync(u=>u.EsPropietario);
 if(propietario!=null)throw new Exception("La cuenta propietaria ya está configurada. No se cambió la contraseña.");
 if(await db.Usuarios.AnyAsync(u=>u.NombreUsuario==dato.Usuario))throw new Exception("Ese nombre ya está en uso. No se modificó ninguna cuenta existente.");
 db.Usuarios.Add(new Usuario{Nombre="Propietario Kensei",NombreUsuario=dato.Usuario,PasswordHash=new PasswordService().HashPassword(dato.Password),EmpresaId=null,EsSuperUsuario=true,EsPropietario=true});
 await db.SaveChangesAsync();await tx.CommitAsync();Console.WriteLine("Propietario kensei configurado. Puede entrar en todas las empresas y atender soporte sin consumir cupo.");return 0;
}catch(Exception e){Console.Error.WriteLine(e is Microsoft.Data.SqlClient.SqlException?"No se completó la configuración. Revisa la conexión local y la versión instalada.":e.Message);return 1;}
record Entrada(string Usuario,string Password);