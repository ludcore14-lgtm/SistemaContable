using SistemaContable.Api.Services;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Services.Empresas;
using SistemaContable.Api.Services.Contabilidad;
using SistemaContable.Api.Services.Seguridad;

namespace SistemaContable.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSqlServerDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "No se configuró la cadena de conexión 'ConnectionStrings:DefaultConnection'.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddDataProtection();
        services.AddScoped<ActivosContablesService>();
        services.AddScoped<SistemaContable.Api.Services.Tienda.TiendaCatalogoService>();
        services.AddScoped<SistemaContable.Api.Services.Fel.ConexionFel>();
        services.AddScoped<ConciliacionesService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.AnticiposProveedorService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.AplicacionesSaldoProveedorService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.ReversionesPagoService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.PagosProveedorService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.EstadoProveedorService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.NotasCreditoService>();
        services.AddScoped<SistemaContable.Api.Services.Compras.FacturasCompraService>();
        services.AddSingleton<ISystemStatusService, SystemStatusService>();
        services.AddScoped<IEmpresaService, EmpresaService>();
        services.AddScoped<ICuentaContableService, CuentaContableService>();
        services.AddScoped<IPeriodoContableService, PeriodoContableService>();
        services.AddScoped<IAsientoContableService, AsientoContableService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.CatalogoInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.MovimientosInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.AjustesInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.KardexInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.ValoracionInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.ContabilizacionInventarioService>();
        services.AddScoped<SistemaContable.Api.Services.Inventario.CorreccionCostoService>();
        services.AddHttpClient<SistemaContable.Api.Services.Inventario.TipoCambioBanguatService>(c => c.Timeout = TimeSpan.FromSeconds(12));

        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<
            IInicializacionSeguridadService,
            InicializacionSeguridadService>();
        services.AddScoped<IPermisoCatalogoService, PermisoCatalogoService>();
        services.AddScoped<IRolService, RolService>();

        return services;
    }
}
