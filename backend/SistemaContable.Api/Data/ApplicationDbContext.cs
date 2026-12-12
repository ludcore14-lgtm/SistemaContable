using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Data;

public sealed partial class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IConfiguration? licenciaConfig = null)
    : DbContext(options)
{
    internal IConfiguration? LicenciaConfig => licenciaConfig;
    public DbSet<ChatConversacion> ChatConversaciones => Set<ChatConversacion>();
    public DbSet<ChatMensaje> ChatMensajes => Set<ChatMensaje>();
    public DbSet<LicenciaEmpresa> LicenciasEmpresa => Set<LicenciaEmpresa>();
    public DbSet<AvisoInterno> AvisosInternos => Set<AvisoInterno>();
    public DbSet<CuentaCorreo> CuentasCorreo => Set<CuentaCorreo>();
    public DbSet<CorreoProgramado> CorreosProgramados => Set<CorreoProgramado>();
    public DbSet<ImagenEmpresa> ImagenesEmpresa => Set<ImagenEmpresa>();
    public DbSet<EventoAgenda> EventosAgenda => Set<EventoAgenda>();
    public DbSet<PacienteConsulta> PacientesConsulta => Set<PacienteConsulta>();
    public DbSet<FichaMedica> FichasMedicas => Set<FichaMedica>();
    public DbSet<ReprogramacionCita> ReprogramacionesCita => Set<ReprogramacionCita>();
    public DbSet<ConsultaAgenda> ConsultasAgenda => Set<ConsultaAgenda>();
    public DbSet<ContabilidadActivo> ContabilidadesActivos => Set<ContabilidadActivo>();
    public DbSet<OperacionContableActivo> OperacionesContablesActivos => Set<OperacionContableActivo>();
    public DbSet<ImportacionCostoInicial> ImportacionesCostosIniciales => Set<ImportacionCostoInicial>();
    public DbSet<EmpleadoActivo> EmpleadosActivos => Set<EmpleadoActivo>();
    public DbSet<ControlActivoFijo> ActivosFijos => Set<ControlActivoFijo>();
    public DbSet<EventoActivoFijo> EventosActivosFijos => Set<EventoActivoFijo>();
    public DbSet<TipoArticulo> TiposArticulo => Set<TipoArticulo>();
    public DbSet<RecetaProduccion> RecetasProduccion => Set<RecetaProduccion>();
    public DbSet<OrdenProduccion> OrdenesProduccion => Set<OrdenProduccion>();
    public DbSet<ImportacionCatalogo> ImportacionesCatalogo => Set<ImportacionCatalogo>();
    public DbSet<LiquidacionTarjeta> LiquidacionesTarjeta => Set<LiquidacionTarjeta>();
    public DbSet<CobroLiquidacionTarjeta> CobrosLiquidacionTarjeta => Set<CobroLiquidacionTarjeta>();
    public DbSet<NotaCreditoVenta> NotasCreditoVenta => Set<NotaCreditoVenta>();
    public DbSet<AnticipoCliente> AnticiposCliente => Set<AnticipoCliente>();
    public DbSet<UsoAnticipoCliente> UsosAnticipoCliente => Set<UsoAnticipoCliente>();
    public DbSet<ConfiguracionVentaContable> ConfiguracionesVentaContable => Set<ConfiguracionVentaContable>();
    public DbSet<CuentaCobrarVenta> CuentasCobrarVenta => Set<CuentaCobrarVenta>();
    public DbSet<CobroVenta> CobrosVenta => Set<CobroVenta>();
    public DbSet<CuentaBancaria> CuentasBancarias => Set<CuentaBancaria>();
    public DbSet<ConciliacionBancaria> ConciliacionesBancarias => Set<ConciliacionBancaria>();
    public DbSet<EventoConciliacion> EventosConciliacion => Set<EventoConciliacion>();
    public DbSet<ReservaConciliacion> ReservasConciliacion => Set<ReservaConciliacion>();
    public DbSet<AnticipoProveedor> AnticiposProveedor => Set<AnticipoProveedor>();
    public DbSet<AplicacionAnticipoProveedor> AplicacionesAnticipoProveedor => Set<AplicacionAnticipoProveedor>();
    public DbSet<ReversionAnticipoProveedor> ReversionesAnticipoProveedor => Set<ReversionAnticipoProveedor>();
    public DbSet<AplicacionSaldoProveedor> AplicacionesSaldoProveedor => Set<AplicacionSaldoProveedor>();
    public DbSet<NotaCreditoCompra> NotasCreditoCompra => Set<NotaCreditoCompra>();
    public DbSet<LineaNotaCreditoCompra> LineasNotaCreditoCompra => Set<LineaNotaCreditoCompra>();
    public DbSet<ReversionPagoProveedor> ReversionesPagoProveedor => Set<ReversionPagoProveedor>();
    public DbSet<PagoProveedor> PagosProveedor => Set<PagoProveedor>();
    public DbSet<FacturaCompra> FacturasCompra => Set<FacturaCompra>();
    public DbSet<LineaFacturaCompra> LineasFacturaCompra => Set<LineaFacturaCompra>();
    public DbSet<PreparacionFacturaVenta> PreparacionesFacturaVenta => Set<PreparacionFacturaVenta>();
    public DbSet<EntregaVenta> EntregasVenta => Set<EntregaVenta>();
    public DbSet<LineaEntregaVenta> LineasEntregaVenta => Set<LineaEntregaVenta>();
    public DbSet<DocumentoVenta> DocumentosVenta => Set<DocumentoVenta>();
    public DbSet<TiendaCliente> TiendaClientes => Set<TiendaCliente>();
    public DbSet<PedidoTienda> PedidosTienda => Set<PedidoTienda>();
    public DbSet<OfertaTienda> OfertasTienda => Set<OfertaTienda>();
    public DbSet<TiendaIntegracion> TiendaIntegraciones => Set<TiendaIntegracion>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<IntegracionInventario> IntegracionesInventario => Set<IntegracionInventario>();
    public DbSet<AsientoInventario> AsientosInventario => Set<AsientoInventario>();
    public DbSet<CorreccionCostoInventario> CorreccionesCostosInventario => Set<CorreccionCostoInventario>();
    public DbSet<ValoracionInventario> ValoracionesInventario => Set<ValoracionInventario>();
    public DbSet<CostoMovimientoInventario> CostosMovimientosInventario => Set<CostoMovimientoInventario>();
    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();
    public DbSet<ExistenciaInventario> ExistenciasInventario => Set<ExistenciaInventario>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<CuentaContable> CuentasContables => Set<CuentaContable>();
    public DbSet<PeriodoContable> PeriodosContables => Set<PeriodoContable>();
    public DbSet<AsientoContable> AsientosContables => Set<AsientoContable>();
    public DbSet<DetalleAsiento> DetallesAsiento => Set<DetalleAsiento>();
    public DbSet<Articulo> Articulos => Set<Articulo>();
    public DbSet<Bodega> Bodegas => Set<Bodega>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<ArticuloBodega> ArticulosBodegas => Set<ArticuloBodega>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioEmpresa> UsuarioEmpresas => Set<UsuarioEmpresa>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<UsuarioEmpresaRol> UsuarioEmpresaRoles => Set<UsuarioEmpresaRol>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurarRh();
        modelBuilder.ConfigurarEducacion();
        modelBuilder.Entity<ReprogramacionCita>(e => {
            e.HasIndex(x => new { x.EmpresaId, x.CitaId, x.VersionCita }).IsUnique();
            e.Property(x => x.Motivo).HasMaxLength(1000);
            e.Property(x => x.ProfesionalAnterior).HasMaxLength(160);
            e.Property(x => x.ProfesionalNuevo).HasMaxLength(160);
            e.Property(x => x.Usuario).HasMaxLength(220);
            e.HasOne<EventoAgenda>().WithMany().HasForeignKey(x => x.CitaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<FichaMedica>(e => {
            e.HasIndex(x => new { x.EmpresaId, x.ConsultaOrigenId }).IsUnique().HasFilter("[ConsultaOrigenId] IS NOT NULL");
            e.HasOne<ConsultaAgenda>().WithMany().HasForeignKey(x => x.ConsultaOrigenId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AvisoInterno>(e=>{
            e.HasIndex(x=>new{x.EmpresaId,x.UsuarioId,x.EnviarUtc});
            e.HasIndex(x=>new{x.EmpresaId,x.EmisorId,x.SolicitudId,x.UsuarioId}).IsUnique();
            e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x=>x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne<Usuario>().WithMany().HasForeignKey(x=>x.EmisorId).OnDelete(DeleteBehavior.NoAction);
        });
        modelBuilder.Entity<CuentaCorreo>().HasIndex(x=>new{x.EmpresaId,x.UsuarioId}).IsUnique();
        modelBuilder.Entity<ImagenEmpresa>().HasIndex(x=>x.EmpresaId).IsUnique();
        modelBuilder.Entity<CorreoProgramado>().HasIndex(x=>new{x.Estado,x.EnviarUtc});
        modelBuilder.ApplyConfiguration(new AgendaConfiguration());
        modelBuilder.ApplyConfiguration(new PacienteConfiguration());
        modelBuilder.ApplyConfiguration(new ConsultaConfiguration());
        modelBuilder.Entity<FichaMedica>(e => {
            e.HasIndex(x => new { x.EmpresaId, x.PacienteId, x.Version }).IsUnique();
            e.HasOne<PacienteConsulta>().WithMany().HasForeignKey(x => x.PacienteId).OnDelete(DeleteBehavior.NoAction);
            e.Property(x => x.EstadoAlergias).HasMaxLength(20);
            e.Property(x => x.Alergias).HasMaxLength(2000);
            e.Property(x => x.AntecedentesPersonales).HasMaxLength(5000);
            e.Property(x => x.AntecedentesFamiliares).HasMaxLength(5000);
            e.Property(x => x.MedicamentosActuales).HasMaxLength(5000);
            e.Property(x => x.Profesional).HasMaxLength(200);
        });
        modelBuilder.Entity<ContabilidadActivo>(e=>{
            e.HasIndex(x=>new{x.EmpresaId,x.ActivoId}).IsUnique();
            foreach(var n in new[]{"Costo","Residual","Acumulada"}) e.Property<decimal>(n).HasPrecision(18,2);
            e.HasOne<ControlActivoFijo>().WithMany().HasForeignKey(x=>x.ActivoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Bodega>().WithMany().HasForeignKey(x=>x.BodegaId).OnDelete(DeleteBehavior.Restrict);
            foreach(var n in new[]{"CuentaActivoId","CuentaAcumuladaId","CuentaGastoId","CuentaGananciaId","CuentaPerdidaId"}) e.HasOne<CuentaContable>().WithMany().HasForeignKey(n).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<OperacionContableActivo>(e=>{
            e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();
            e.HasIndex(x=>new{x.ActivoId,x.Fecha}).IsUnique().HasFilter("[Tipo] = 'Depreciacion'");
            e.Property(x=>x.Tipo).HasMaxLength(30); e.Property(x=>x.Motivo).HasMaxLength(500); e.Property(x=>x.Usuario).HasMaxLength(200); e.Property(x=>x.Huella).HasMaxLength(64); e.Property(x=>x.Importe).HasPrecision(18,2);
            e.HasOne<ControlActivoFijo>().WithMany().HasForeignKey(x=>x.ActivoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<MovimientoInventario>().WithMany().HasForeignKey(x=>x.MovimientoId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ImportacionCostoInicial>(e=>{e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Usuario).HasMaxLength(200);e.Property(x=>x.Huella).HasMaxLength(64);e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<EmpleadoActivo>(e=>{e.ToTable("EmpleadosActivos");e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(200);e.Property(x=>x.Area).HasMaxLength(100);e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<ControlActivoFijo>(e=>{e.ToTable("ActivosFijos");e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Huella).HasMaxLength(64);e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.Serie}).IsUnique().HasFilter("[Serie] IS NOT NULL");e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(200);e.Property(x=>x.Serie).HasMaxLength(100);e.Property(x=>x.Ubicacion).HasMaxLength(200);e.Property(x=>x.ReferenciaAdquisicion).HasMaxLength(200);e.Property(x=>x.CostoReferenciaGtq).HasPrecision(18,2);e.HasOne<Articulo>().WithMany().HasForeignKey(x=>x.ArticuloId).OnDelete(DeleteBehavior.Restrict);e.HasOne<EmpleadoActivo>().WithMany().HasForeignKey(x=>x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<EventoActivoFijo>(e=>{e.ToTable("EventosActivosFijos");e.HasIndex(x=>new{x.ActivoId,x.Numero}).IsUnique();e.Property(x=>x.Tipo).HasMaxLength(30);e.Property(x=>x.Empleado).HasMaxLength(250);e.Property(x=>x.Ubicacion).HasMaxLength(200);e.Property(x=>x.Motivo).HasMaxLength(500);e.Property(x=>x.Usuario).HasMaxLength(200);e.HasOne<ControlActivoFijo>().WithMany().HasForeignKey(x=>x.ActivoId).OnDelete(DeleteBehavior.Restrict);e.HasOne<EmpleadoActivo>().WithMany().HasForeignKey(x=>x.EmpleadoId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<TipoArticulo>(e=>{e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.Prefijo}).IsUnique();e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(100);e.Property(x=>x.Comportamiento).HasMaxLength(30);e.Property(x=>x.Prefijo).HasMaxLength(12);e.Property(x=>x.Usuario).HasMaxLength(200);});
        modelBuilder.Entity<Articulo>().HasOne<TipoArticulo>().WithMany().HasForeignKey(x=>x.TipoArticuloId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<RecetaProduccion>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.Codigo}).IsUnique();e.Property(x=>x.Codigo).HasMaxLength(30);e.Property(x=>x.Nombre).HasMaxLength(200);e.Property(x=>x.Usuario).HasMaxLength(200);e.HasOne<Articulo>().WithMany().HasForeignKey(x=>x.ProductoId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<OrdenProduccion>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.RecetaNombre).HasMaxLength(200);e.Property(x=>x.Estado).HasMaxLength(30);e.Property(x=>x.Usuario).HasMaxLength(200);e.Property(x=>x.ConfirmadaPor).HasMaxLength(200);e.Property(x=>x.AnuladaPor).HasMaxLength(200);e.Property(x=>x.MotivoAnulacion).HasMaxLength(500);e.Property(x=>x.Cantidad).HasPrecision(18,4);e.Property(x=>x.CostoTotal).HasPrecision(28,8);e.HasOne<RecetaProduccion>().WithMany().HasForeignKey(x=>x.RecetaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<ImportacionCatalogo>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.Usuario).HasMaxLength(200);});
        modelBuilder.Entity<LiquidacionTarjeta>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.HasIndex(x=>new{x.EmpresaId,x.Numero}).IsUnique();foreach(var n in new[]{"Bruto","Neto","Comision","Retencion"})e.Property<decimal>(n).HasPrecision(18,2);e.Property(x=>x.TipoCambio).HasPrecision(18,6);e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.Referencia).HasMaxLength(100);e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Usuario).HasMaxLength(200);e.Property(x=>x.MotivoAnulacion).HasMaxLength(500);e.Property(x=>x.AnuladaPor).HasMaxLength(200);e.HasOne<AsientoContable>().WithMany().HasForeignKey(x=>x.AsientoId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<CobroLiquidacionTarjeta>(e=>{e.HasKey(x=>new{x.LiquidacionId,x.CobroId});e.HasOne<LiquidacionTarjeta>().WithMany().HasForeignKey(x=>x.LiquidacionId).OnDelete(DeleteBehavior.Restrict);e.HasOne<CobroVenta>().WithMany().HasForeignKey(x=>x.CobroId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<Empresa>().Property(x=>x.RegimenIva).HasMaxLength(25).HasDefaultValue("SinConfigurar");
        modelBuilder.Entity<NotaCreditoVenta>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();foreach(var n in new[]{"Total","Base","Iva","AplicadoDeuda","SaldoFavor"})e.Property<decimal>(n).HasPrecision(18,2);e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.FacturaNumero).HasMaxLength(30);e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Tratamiento).HasMaxLength(30);e.Property(x=>x.Motivo).HasMaxLength(500);e.Property(x=>x.Usuario).HasMaxLength(200);e.Property(x=>x.Estado).HasMaxLength(30);e.HasOne<PreparacionFacturaVenta>().WithMany().HasForeignKey(x=>x.FacturaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<AnticipoCliente>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Importe).HasPrecision(18,2);e.Property(x=>x.TipoCambio).HasPrecision(18,6);e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.Numero).HasMaxLength(30);e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Metodo).HasMaxLength(30);e.Property(x=>x.Referencia).HasMaxLength(100);e.Property(x=>x.Usuario).HasMaxLength(200);e.HasOne<Cliente>().WithMany().HasForeignKey(x=>x.ClienteId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<UsoAnticipoCliente>(e=>{e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Importe).HasPrecision(18,2);e.Property(x=>x.Tipo).HasMaxLength(20);e.Property(x=>x.Motivo).HasMaxLength(500);e.Property(x=>x.Usuario).HasMaxLength(200);e.HasOne<AnticipoCliente>().WithMany().HasForeignKey(x=>x.AnticipoId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<ConfiguracionVentaContable>(e=>{e.ToTable("ConfiguracionesVentaContable");e.HasKey(x=>x.EmpresaId);e.Property(x=>x.Usuario).HasMaxLength(200);});
        modelBuilder.Entity<CuentaCobrarVenta>(e=>{e.ToTable("CuentasCobrarVenta");e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.FacturaId}).IsUnique();e.Property(x=>x.Total).HasPrecision(18,2);e.Property(x=>x.TotalGtq).HasPrecision(18,2);e.Property(x=>x.TipoCambio).HasPrecision(10,6);e.Property(x=>x.Moneda).HasMaxLength(3);e.Property(x=>x.Usuario).HasMaxLength(200);e.HasOne<PreparacionFacturaVenta>().WithMany().HasForeignKey(x=>x.FacturaId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.Entity<CobroVenta>(e=>{e.ToTable("CobrosVenta");e.HasKey(x=>x.Id);e.HasIndex(x=>new{x.EmpresaId,x.SolicitudId}).IsUnique();e.Property(x=>x.Importe).HasPrecision(18,2);e.Property(x=>x.Metodo).HasMaxLength(30);e.Property(x=>x.Referencia).HasMaxLength(100);e.Property(x=>x.Usuario).HasMaxLength(200);e.Property(x=>x.Huella).HasMaxLength(64);e.Property(x=>x.MotivoAnulacion).HasMaxLength(500);e.Property(x=>x.AnuladoPor).HasMaxLength(200);e.HasOne<CuentaCobrarVenta>().WithMany().HasForeignKey(x=>x.CuentaCobrarId).OnDelete(DeleteBehavior.Restrict);});
        modelBuilder.ConfigurarConciliaciones();
        modelBuilder.ConfigurarAnticiposProveedor();
        modelBuilder.ConfigurarAplicacionesSaldoProveedor();
        modelBuilder.ConfigurarNotasCredito();
        modelBuilder.ConfigurarReversionesPago();
        modelBuilder.ConfigurarPagosProveedor();
        modelBuilder.ConfigurarFacturasCompra();
        modelBuilder.ConfigurarProveedores();
        modelBuilder.ConfigurarClientes();
        modelBuilder.ConfigurarDocumentosVenta();
        modelBuilder.ConfigurarEntregasVenta();
        modelBuilder.ConfigurarPreparacionesFacturaVenta();
        modelBuilder.ConfigurarMovimientos();
        modelBuilder.ConfigurarValoracion();
        modelBuilder.ConfigurarCorreccionesCosto();
        modelBuilder.ConfigurarIntegracionInventario();
        ConfigurarMaestro<UnidadMedida>(modelBuilder, "UnidadesMedida");
        modelBuilder.Entity<UnidadMedida>(entity =>
        {
            entity.Property(x => x.PermiteDecimales)
                .HasDefaultValue(false);
        });
        ConfigurarMaestro<Bodega>(modelBuilder, "Bodegas");
        ConfigurarMaestro<Articulo>(modelBuilder, "Articulos");
        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.Property(x => x.TiendaVisible).HasDefaultValue(false);
            entity.Property(x => x.TipoProducto).HasMaxLength(30);
            entity.Property(x => x.PrecioVentaGTQ).HasPrecision(12,2);
            entity.Property(x => x.PrecioVentaUSD).HasPrecision(12,2);
            entity.HasOne<UnidadMedida>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.UnidadMedidaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Bodega>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.BodegaPredeterminadaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<TiendaCliente>(e => {
            e.ToTable("TiendaClientes"); e.HasIndex(x => new { x.EmpresaId, x.Correo }).IsUnique();
            e.Property(x => x.Correo).HasMaxLength(254); e.Property(x => x.Nombre).HasMaxLength(160);
            e.Property(x => x.Telefono).HasMaxLength(40); e.Property(x => x.PasswordHash).HasMaxLength(500);
            e.Property(x => x.TokenHash).HasMaxLength(64); e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PedidoTienda>(e => {
            e.ToTable("PedidosTienda"); e.HasIndex(x => new { x.EmpresaId, x.Numero }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.Estado, x.CreatedAtUtc }); e.Property(x => x.Numero).HasMaxLength(30);
            e.Property(x => x.Estado).HasMaxLength(30); e.Property(x => x.Moneda).HasMaxLength(3);
            e.Property(x => x.Total).HasPrecision(18,2); e.Property(x => x.DireccionEntrega).HasMaxLength(500);
            e.Property(x => x.ReferenciaERP).HasMaxLength(100); e.Property(x => x.ClienteNombre).HasMaxLength(160); e.Property(x => x.ClienteCorreo).HasMaxLength(254); e.Property(x => x.ClienteTelefono).HasMaxLength(40); e.Property(x => x.Origen).HasMaxLength(40);
            e.HasIndex(x => new { x.EmpresaId, x.ReferenciaERP }).IsUnique().HasFilter("[ReferenciaERP] IS NOT NULL");
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<TiendaCliente>().WithMany().HasForeignKey(x => x.TiendaClienteId).OnDelete(DeleteBehavior.Restrict).IsRequired(false);
        });
        modelBuilder.Entity<OfertaTienda>(e => {
            e.ToTable("OfertasTienda"); e.Property(x => x.Nombre).HasMaxLength(100); e.Property(x => x.PorcentajeDescuento).HasPrecision(5,2);
            e.HasIndex(x => new { x.EmpresaId, x.ArticuloId }).IsUnique().HasFilter("[ArticuloId] IS NOT NULL");
            e.HasIndex(x => new { x.EmpresaId, x.TipoArticuloId }).IsUnique().HasFilter("[TipoArticuloId] IS NOT NULL");
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Articulo>().WithMany().HasForeignKey(x => x.ArticuloId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<TipoArticulo>().WithMany().HasForeignKey(x => x.TipoArticuloId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<TiendaIntegracion>(e => {
            e.ToTable("TiendaIntegraciones"); e.Property(x => x.Nombre).HasMaxLength(100); e.Property(x => x.ApiKeyHash).HasMaxLength(64);
            e.HasIndex(x => x.ApiKeyHash).IsUnique(); e.HasIndex(x => x.EmpresaId).IsUnique();
            e.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ArticuloBodega>(entity =>
        {
            entity.ToTable("ArticulosBodegas");
            entity.HasKey(x => new { x.EmpresaId, x.ArticuloId, x.BodegaId });
            entity.HasOne<Articulo>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.ArticuloId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Bodega>().WithMany()
                .HasForeignKey(x => new { x.EmpresaId, x.BodegaId })
                .HasPrincipalKey(x => new { x.EmpresaId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Empresa>(entity =>
        {
            entity.ToTable("Empresas");
            entity.Property(x => x.CodigoInstitucion).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.CodigoInstitucion).IsUnique();
            entity.HasKey(empresa => empresa.Id);

            entity.Property(empresa => empresa.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(empresa => empresa.Nit)
                .HasMaxLength(25);

            entity.HasIndex(empresa => empresa.Nit)
                .IsUnique()
                .HasFilter("[Nit] IS NOT NULL");

            entity.Property(empresa => empresa.Activa)
                .HasDefaultValue(true);
        });

        modelBuilder.Entity<CuentaContable>(entity =>
        {
            entity.ToTable("CuentasContables");
            entity.HasKey(cuenta => cuenta.Id);

            entity.Property(cuenta => cuenta.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(cuenta => cuenta.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(cuenta => cuenta.Tipo)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(cuenta => cuenta.Activa)
                .HasDefaultValue(true);

            entity.HasIndex(cuenta => new { cuenta.EmpresaId, cuenta.Codigo })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(cuenta => cuenta.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<CuentaContable>()
                .WithMany()
                .HasForeignKey(cuenta => cuenta.CuentaPadreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PeriodoContable>(entity =>
        {
            entity.ToTable("PeriodosContables");

            entity.HasKey(periodo => periodo.Id);

            entity.Property(periodo => periodo.FechaInicio)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(periodo => periodo.FechaFin)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(periodo => periodo.Cerrado)
                .HasDefaultValue(false);

            entity.HasIndex(periodo => new
                    {
                        periodo.EmpresaId,
                        periodo.Anio,
                        periodo.Mes
                    })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(periodo => periodo.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AsientoContable>(entity =>
        {
            entity.Property(x => x.Moneda).HasMaxLength(3).HasDefaultValue("GTQ");
            entity.Property(x => x.TipoCambio).HasPrecision(18,6).HasDefaultValue(1m);
            entity.Property(x => x.FuenteTipoCambio).HasMaxLength(100).HasDefaultValue("Moneda base");
            entity.ToTable("AsientosContables");

            entity.HasKey(asiento => asiento.Id);

            entity.Property(asiento => asiento.Fecha)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(asiento => asiento.Concepto)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(asiento => asiento.TipoDocumento)
                .HasMaxLength(50);

            entity.Property(asiento => asiento.DocumentoReferencia)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.CreatedBy)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.Anulado)
                .HasDefaultValue(false);

            entity.Property(asiento => asiento.FechaAnulacionUtc);

            entity.Property(asiento => asiento.AnuladoPor)
                .HasMaxLength(100);

            entity.Property(asiento => asiento.MotivoAnulacion)
                .HasMaxLength(500);

            entity.HasIndex(asiento => new
                    {
                        asiento.EmpresaId,
                        asiento.Numero
                    })
                .IsUnique();

            entity.HasOne<Empresa>()
                .WithMany()
                .HasForeignKey(asiento => asiento.EmpresaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<PeriodoContable>()
                .WithMany()
                .HasForeignKey(asiento => asiento.PeriodoContableId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DetalleAsiento>(entity =>
        {
            entity.Property(x => x.DebeOriginal).HasPrecision(18,2);
            entity.Property(x => x.HaberOriginal).HasPrecision(18,2);
            entity.ToTable("DetallesAsiento");

            entity.HasKey(detalle => detalle.Id);

            entity.Property(detalle => detalle.Descripcion)
                .HasMaxLength(300);

            entity.Property(detalle => detalle.Debe)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(detalle => detalle.Haber)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.HasOne<AsientoContable>()
                .WithMany()
                .HasForeignKey(detalle => detalle.AsientoContableId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<CuentaContable>()
                .WithMany()
                .HasForeignKey(detalle => detalle.CuentaContableId)
                .OnDelete(DeleteBehavior.Restrict);
        });


    modelBuilder.Entity<Usuario>(entity =>
{
    entity.ToTable("Usuarios");

    entity.HasKey(usuario => usuario.Id);

    entity.Property(usuario => usuario.Nombre)
        .HasMaxLength(200)
        .IsRequired();

    entity.Property(usuario => usuario.Correo).HasMaxLength(200);
    entity.Property(x => x.NombreUsuario).HasMaxLength(50).IsRequired();
    entity.HasIndex(x => new { x.EmpresaId, x.NombreUsuario }).IsUnique().HasFilter(null);
    entity.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
    entity.Property(x => x.Apellidos).HasMaxLength(200).IsRequired();
    entity.Property(x => x.Area).HasMaxLength(100);

    entity.Property(usuario => usuario.PasswordHash)
        .HasMaxLength(500)
        .IsRequired();

    entity.Property(usuario => usuario.Activo)
        .HasDefaultValue(true);

    entity.Property(x => x.EsSuperUsuario)
        .HasDefaultValue(false);

    entity.HasIndex(usuario => new { usuario.EmpresaId, usuario.Correo })
        .IsUnique().HasFilter("[Correo] IS NOT NULL");
});

modelBuilder.Entity<UsuarioEmpresa>(entity =>
{
    entity.ToTable("UsuarioEmpresas");

    entity.HasKey(usuarioEmpresa => usuarioEmpresa.Id);

    entity.Property(usuarioEmpresa => usuarioEmpresa.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(usuarioEmpresa => new
    {
        usuarioEmpresa.UsuarioId,
        usuarioEmpresa.EmpresaId
    }).IsUnique();

    entity.HasOne<Usuario>()
        .WithMany()
        .HasForeignKey(usuarioEmpresa => usuarioEmpresa.UsuarioId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne<Empresa>()
        .WithMany()
        .HasForeignKey(usuarioEmpresa => usuarioEmpresa.EmpresaId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne<Bodega>()
        .WithMany()
        .HasForeignKey(usuarioEmpresa => usuarioEmpresa.BodegaPosId)
        .OnDelete(DeleteBehavior.Restrict);
});

modelBuilder.Entity<Rol>(entity =>
{
    entity.ToTable("Roles");

    entity.HasKey(rol => rol.Id);

    entity.Property(rol => rol.Nombre)
        .HasMaxLength(100)
        .IsRequired();

    entity.Property(rol => rol.Descripcion)
        .HasMaxLength(300);

    entity.Property(rol => rol.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(rol => new
    {
        rol.EmpresaId,
        rol.Nombre
    }).IsUnique();

    entity.HasOne<Empresa>()
        .WithMany()
        .HasForeignKey(rol => rol.EmpresaId)
        .OnDelete(DeleteBehavior.Restrict);
});

modelBuilder.Entity<Permiso>(entity =>
{
    entity.ToTable("Permisos");

    entity.HasKey(permiso => permiso.Id);

    entity.Property(permiso => permiso.Codigo)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(permiso => permiso.Nombre)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(permiso => permiso.Modulo)
        .HasMaxLength(100)
        .IsRequired();

    entity.Property(permiso => permiso.Descripcion)
        .HasMaxLength(300);

    entity.Property(permiso => permiso.Activo)
        .HasDefaultValue(true);

    entity.HasIndex(permiso => permiso.Codigo)
        .IsUnique();
});

modelBuilder.Entity<RolPermiso>(entity =>
{
    entity.ToTable("RolPermisos");

    entity.HasKey(rolPermiso => new
    {
        rolPermiso.RolId,
        rolPermiso.PermisoId
    });

    entity.HasOne<Rol>()
        .WithMany()
        .HasForeignKey(rolPermiso => rolPermiso.RolId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne<Permiso>()
        .WithMany()
        .HasForeignKey(rolPermiso => rolPermiso.PermisoId)
        .OnDelete(DeleteBehavior.Cascade);
});

modelBuilder.Entity<UsuarioEmpresaRol>(entity =>
{
    entity.ToTable("UsuarioEmpresaRoles");

    entity.HasKey(usuarioEmpresaRol => new
    {
        usuarioEmpresaRol.UsuarioEmpresaId,
        usuarioEmpresaRol.RolId
    });

    entity.HasOne<UsuarioEmpresa>()
        .WithMany()
        .HasForeignKey(usuarioEmpresaRol => usuarioEmpresaRol.UsuarioEmpresaId)
        .OnDelete(DeleteBehavior.Cascade);

    entity.HasOne<Rol>()
        .WithMany()
        .HasForeignKey(usuarioEmpresaRol => usuarioEmpresaRol.RolId)
        .OnDelete(DeleteBehavior.Restrict);
});


        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<ChatConversacion>(b => {
            b.HasKey(x => x.Id); b.Property(x => x.Tipo).HasMaxLength(16);
            b.HasIndex(x => new { x.EmpresaId, x.Tipo, x.ParticipanteAId, x.ParticipanteBId }).IsUnique().HasFilter(null);
            b.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ParticipanteAId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ParticipanteBId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ChatMensaje>(b => {
            b.HasKey(x => x.Id); b.Property(x => x.Id).ValueGeneratedOnAdd(); b.Property(x => x.Texto).HasMaxLength(4000);
            b.HasIndex(x => new { x.ConversacionId, x.Id });
            b.HasIndex(x => new { x.EmisorId, x.CreadoUtc });
            b.HasIndex(x => new { x.ConversacionId, x.EmisorId, x.SolicitudId }).IsUnique();
            b.HasOne<ChatConversacion>().WithMany().HasForeignKey(x => x.ConversacionId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Usuario>().WithMany().HasForeignKey(x => x.EmisorId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<LicenciaEmpresa>(b => {
            b.HasKey(x => x.EmpresaId);
            b.Property(x => x.DocumentoJson).HasMaxLength(24000);
            b.HasOne<Empresa>().WithOne().HasForeignKey<LicenciaEmpresa>(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarMaestro<T>(ModelBuilder modelBuilder, string tabla) where T : RegistroInventario
    {
        var entity = modelBuilder.Entity<T>();
        entity.HasBaseType((Type?)null);
        entity.ToTable(tabla);
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
        entity.Property(x => x.Nombre).HasMaxLength(200).IsRequired();
        entity.HasIndex(x => new { x.EmpresaId, x.Codigo }).IsUnique();
        entity.HasAlternateKey(x => new { x.EmpresaId, x.Id });
        entity.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
    }

    public override int SaveChanges()
    {
        SetAuditDates();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetAuditDates();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void SetAuditDates()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(entity => entity.CreatedAtUtc).CurrentValue = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAtUtc).IsModified = false;
                entry.Property(entity => entity.UpdatedAtUtc).CurrentValue = now;
            }
        }
    }
}
