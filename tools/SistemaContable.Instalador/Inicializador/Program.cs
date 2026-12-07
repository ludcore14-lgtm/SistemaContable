using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;
using SistemaContable.Api.Services.Seguridad;
using System.Text.Json;

Console.InputEncoding=new System.Text.UTF8Encoding(false);
Console.OutputEncoding=new System.Text.UTF8Encoding(false);
try
{
    var input = JsonSerializer.Deserialize<Input>(Console.ReadLine() ?? "") ?? throw new Exception("Faltan datos iniciales.");
    if (!System.Text.RegularExpressions.Regex.IsMatch(input.Database, "^KENSEI_[a-f0-9]{16}$")) throw new Exception("Nombre de base no valido.");
    if(!input.SoloMigrar) {
        if(string.IsNullOrWhiteSpace(input.Empresa)||input.Empresa.Length>150||input.Usuario!="kensei")throw new Exception("Indica empresa y usuario propietario kensei.");
        if(input.Password.Length<12||input.Password.Length>128||!input.Password.Any(char.IsUpper)||!input.Password.Any(char.IsLower)||!input.Password.Any(char.IsDigit)||!input.Password.Any(c=>!char.IsLetterOrDigit(c)))throw new Exception("La clave requiere 12 caracteres, mayúscula, minúscula, número y símbolo.");
    }
    var cs = new SqlConnectionStringBuilder { DataSource = input.Server, InitialCatalog = "master", IntegratedSecurity = true, TrustServerCertificate = true };
    await using (var sql = new SqlConnection(cs.ConnectionString))
    {
        await sql.OpenAsync(); await using var cmd = sql.CreateCommand(); cmd.CommandText = "SELECT DB_ID(@name)"; cmd.Parameters.AddWithValue("@name", input.Database);
        var existe=await cmd.ExecuteScalarAsync() is not DBNull;
        if(input.SoloMigrar&&!existe)throw new Exception("No existe la base de esta instalación.");
        if(!input.SoloMigrar&&existe)throw new Exception("La base ya existe. No se reemplazó ni modificó.");
    }
    cs.InitialCatalog = input.Database;
    await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(cs.ConnectionString).Options);
    await db.Database.MigrateAsync();
    if(input.SoloMigrar){Console.WriteLine("Esquema actualizado. Cuentas, usuarios y datos conservados.");var codigos=await db.Empresas.AsNoTracking().Where(x=>x.Activa).OrderBy(x=>x.Nombre).Select(x=>x.CodigoInstitucion).ToListAsync();if(codigos.Count==1)Console.WriteLine("Identificador de institución: "+codigos[0]);else Console.WriteLine("Instituciones activas encontradas: "+codigos.Count+". Se conserva la selección manual.");return 0;}
    var empresa = new Empresa { Nombre = input.Empresa.Trim() };
    var usuario = new Usuario { Nombre = "Propietario Kensei", NombreUsuario = input.Usuario, PasswordHash = new PasswordService().HashPassword(input.Password), EsSuperUsuario = true, EsPropietario = true };
    db.Empresas.Add(empresa); db.Usuarios.Add(usuario);
    db.LicenciasEmpresa.Add(new LicenciaEmpresa{EmpresaId=empresa.Id,Revision=0,DocumentoJson=""});
    db.UsuarioEmpresas.Add(new UsuarioEmpresa { EmpresaId = empresa.Id, UsuarioId = usuario.Id });
    await db.SaveChangesAsync();
    Console.WriteLine("Empresa y administrador creados. Base nueva: " + input.Database);
    Console.WriteLine("Identificador de institución: " + empresa.CodigoInstitucion);
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine("No se completo la instalacion: " + (ex is SqlException ? "Revisa SQL Server Express y el registro de instalacion." : ex.Message));
    return 1;
}
record Input(string Server, string Database, string Empresa="", string Usuario="kensei", string Password="", bool SoloMigrar=false);

