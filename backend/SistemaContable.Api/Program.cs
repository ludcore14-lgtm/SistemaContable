using Microsoft.AspNetCore.DataProtection;
using SistemaContable.Api.Configuration;
using SistemaContable.Api.Extensions;
using SistemaContable.Api.Middleware;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SistemaContable.Api.Services.Seguridad;

var builder = WebApplication.CreateBuilder(args);
var claveEmisor = Path.Combine(AppContext.BaseDirectory, "Licencias", "EmisorPublico.pem");
if (string.IsNullOrWhiteSpace(builder.Configuration["Licencias:ClavePublicaPem"]) && File.Exists(claveEmisor))
    builder.Configuration["Licencias:ClavePublicaPem"] = File.ReadAllText(claveEmisor);

builder.Services.Configure<ApplicationSettings>(
    builder.Configuration.GetSection(ApplicationSettings.SectionName));
builder.Services.AddSqlServerDatabase(builder.Configuration);
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));
    var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "No se encontró la configuración JWT.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key))
{
    throw new InvalidOperationException(
        "No se configuró la clave JWT 'Jwt:Key'.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),

            ValidateLifetime = true,

            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperUsuario", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("esSuperUsuario", "true");
    });
});
var correoProtection=builder.Services.AddDataProtection().SetApplicationName("SistemaContable");
if(OperatingSystem.IsWindows())correoProtection.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SistemaContable","CorreoKeys"))).ProtectKeysWithDpapi();
builder.Services.AddScoped<SistemaContable.Api.Services.Comunicacion.ICorreoTransporte,SistemaContable.Api.Services.Comunicacion.CorreoTransporte>();
builder.Services.AddHostedService<SistemaContable.Api.Services.Comunicacion.CorreoWorker>();
builder.Services.AddApplicationServices();
builder.Services.AddScoped<AccesoAplicacionFilter>();
builder.Services.AddScoped<LicenciaAplicacionFilter>();
builder.Services.AddControllers(o => { o.Filters.AddService<AccesoAplicacionFilter>(); o.Filters.AddService<LicenciaAplicacionFilter>(); })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var permisoCatalogoService =
        scope.ServiceProvider.GetRequiredService<IPermisoCatalogoService>();

    await permisoCatalogoService.SincronizarAsync();
    await SistemaContable.Api.Services.Rh.RhReportesIniciales.Crear(scope.ServiceProvider.GetRequiredService<SistemaContable.Api.Data.ApplicationDbContext>(),builder.Configuration);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");

app.UseAuthentication();
app.Use(async (context, next) => {
    if (context.User.Identity?.IsAuthenticated == true && !context.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase)) {
        var idTexto = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? context.User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(idTexto, out var id) || !JwtTokenService.SesionValida(id, context.User.FindFirst("sid")?.Value)) {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { codigo = "sesion_reemplazada", message = "Tu sesión terminó porque se inició sesión en otro dispositivo o se reinició el servidor. Vuelve a iniciar sesión." }); return;
        }
    }
    await next();
});
app.UseAuthorization();

app.MapControllers();

app.Run();
