using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Data;
public static class RhModelConfiguration{
 public static void ConfigurarRh(this ModelBuilder b){
  Base<RhDepartamento>(b,"RhDepartamentos");Base<RhPuesto>(b,"RhPuestos");Base<RhEmpleado>(b,"RhEmpleados");Base<RhContrato>(b,"RhContratos");Base<RhSolicitud>(b,"RhSolicitudes");Base<RhVacacionMovimiento>(b,"RhVacacionesMovimientos");Base<RhAsistencia>(b,"RhAsistencias");Base<RhDocumento>(b,"RhDocumentos");Base<RhVacante>(b,"RhVacantes");Base<RhCandidato>(b,"RhCandidatos");Base<RhDesarrollo>(b,"RhDesarrollos");Base<RhNomina>(b,"RhNominas");Base<RhNominaDetalle>(b,"RhNominaDetalles");
  Base<RhConfiguracionEmpleado>(b,"RhConfiguracionesEmpleados");Base<RhFeriado>(b,"RhFeriados");Base<RhHoraExtra>(b,"RhHorasExtras");Empleado<RhConfiguracionEmpleado>(b);Empleado<RhHoraExtra>(b);
  b.Entity<RhConfiguracionEmpleado>().HasIndex(x=>new{x.EmpresaId,x.EmpleadoId}).IsUnique();b.Entity<RhConfiguracionEmpleado>().HasIndex(x=>new{x.EmpresaId,x.UsuarioId}).IsUnique().HasFilter("[UsuarioId] IS NOT NULL");
  b.Entity<RhConfiguracionEmpleado>().HasOne<Usuario>().WithMany().HasForeignKey(x=>x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhDepartamento>().HasOne<Usuario>().WithMany().HasForeignKey(x=>x.JefeUsuarioId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhFeriado>().HasIndex(x=>new{x.EmpresaId,x.Fecha}).IsUnique();b.Entity<RhHoraExtra>().HasIndex(x=>new{x.EmpresaId,x.EmpleadoId,x.Fecha}).IsUnique();
  b.Entity<RhPuesto>().Property(x=>x.Nivel).HasDefaultValue(5);
  b.Entity<RhPuesto>().HasOne<RhPuesto>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.PuestoSuperiorId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhEmpleado>().HasOne<RhEmpleado>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.JefeEmpleadoId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhDepartamento>().HasIndex(x=>new{x.EmpresaId,x.Nombre}).IsUnique();
  b.Entity<RhPuesto>().HasIndex(x=>new{x.EmpresaId,x.DepartamentoId,x.Nombre}).IsUnique();
  b.Entity<RhEmpleado>().HasIndex(x=>new{x.EmpresaId,x.EmpleadoActivoId}).IsUnique();
  b.Entity<RhEmpleado>().HasIndex(x=>new{x.EmpresaId,x.Identificacion}).IsUnique().HasFilter("[Identificacion] <> ''");
  b.Entity<RhEmpleado>().HasOne<EmpleadoActivo>().WithMany().HasForeignKey(x=>x.EmpleadoActivoId).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhPuesto>().HasOne<RhDepartamento>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.DepartamentoId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhEmpleado>().HasOne<RhPuesto>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.PuestoId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  Empleado<RhContrato>(b);Empleado<RhSolicitud>(b);Empleado<RhVacacionMovimiento>(b);Empleado<RhAsistencia>(b);Empleado<RhDocumento>(b);Empleado<RhDesarrollo>(b);Empleado<RhNominaDetalle>(b);
  b.Entity<RhVacante>().HasOne<RhPuesto>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.PuestoId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhCandidato>().HasOne<RhVacante>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.VacanteId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhNominaDetalle>().HasOne<RhNomina>().WithMany().HasForeignKey(x=>new{x.EmpresaId,x.NominaId}).HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
  b.Entity<RhNominaDetalle>().HasIndex(x=>new{x.NominaId,x.EmpleadoId}).IsUnique();
  b.Entity<RhAsistencia>().HasIndex(x=>new{x.EmpresaId,x.EmpleadoId,x.Fecha}).IsUnique();
  b.Entity<RhVacacionMovimiento>().HasIndex(x=>new{x.SolicitudId,x.Tipo}).IsUnique().HasFilter("[SolicitudId] IS NOT NULL");
  b.Entity<RhAuditoria>().ToTable("RhAuditoria");b.Entity<RhAuditoria>().HasIndex(x=>new{x.EmpresaId,x.CreatedAtUtc});
 }
 static void Base<T>(ModelBuilder b,string tabla)where T:RhRegistro{
  var e=b.Entity<T>();e.ToTable(tabla);e.HasAlternateKey(x=>new{x.EmpresaId,x.Id});e.HasOne<Empresa>().WithMany().HasForeignKey(x=>x.EmpresaId).OnDelete(DeleteBehavior.Restrict);e.Property(x=>x.Version).IsConcurrencyToken();
  foreach(var p in typeof(T).GetProperties().Where(p=>p.PropertyType==typeof(decimal)||p.PropertyType==typeof(decimal?)))e.Property(p.Name).HasPrecision(18,2);
 }
 static void Empleado<T>(ModelBuilder b)where T:RhRegistro=>b.Entity<T>().HasOne<RhEmpleado>().WithMany().HasForeignKey("EmpresaId","EmpleadoId").HasPrincipalKey(x=>new{x.EmpresaId,x.Id}).OnDelete(DeleteBehavior.Restrict);
}
