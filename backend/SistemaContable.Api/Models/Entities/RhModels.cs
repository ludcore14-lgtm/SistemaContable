using System.ComponentModel.DataAnnotations;
namespace SistemaContable.Api.Models.Entities;
public abstract class RhRegistro:AuditableEntity{public Guid EmpresaId{get;set;} public Guid Version{get;set;}=Guid.NewGuid();}
public sealed class RhDepartamento:RhRegistro{public Guid? JefeUsuarioId{get;set;}[MaxLength(100)]public string Nombre{get;set;}="";public bool Activo{get;set;}=true;}
public sealed class RhPuesto:RhRegistro{public int Nivel{get;set;}=5;public Guid? PuestoSuperiorId{get;set;}public Guid DepartamentoId{get;set;}[MaxLength(100)]public string Nombre{get;set;}="";public bool Activo{get;set;}=true;}
public sealed class RhEmpleado:RhRegistro{public Guid? JefeEmpleadoId{get;set;}
 [MaxLength(30)]public string Codigo{get;set;}="";[MaxLength(200)]public string Nombre{get;set;}="";public Guid EmpleadoActivoId{get;set;}public Guid PuestoId{get;set;}public DateOnly FechaIngreso{get;set;}public DateOnly? FechaBaja{get;set;}public DateOnly? Nacimiento{get;set;}
 [MaxLength(30)]public string Identificacion{get;set;}="";[MaxLength(30)]public string Nit{get;set;}="";[MaxLength(30)]public string Igss{get;set;}="";
 [MaxLength(160)]public string Correo{get;set;}="";[MaxLength(30)]public string Telefono{get;set;}="";[MaxLength(300)]public string Direccion{get;set;}="";[MaxLength(200)]public string ContactoEmergencia{get;set;}="";
 [MaxLength(500)]public string MotivoBaja{get;set;}="";
}
public sealed class RhContrato:RhRegistro{
 public Guid EmpleadoId{get;set;}public DateOnly Inicio{get;set;}public DateOnly? Fin{get;set;}[MaxLength(30)]public string Tipo{get;set;}="Indefinido";[MaxLength(30)]public string Jornada{get;set;}="Diurna";
 public decimal SueldoMensual{get;set;}public decimal BonificacionIncentivo{get;set;}=250;public bool AplicaIgss{get;set;}=true;
 [MaxLength(80)]public string Banco{get;set;}="";[MaxLength(50)]public string Cuenta{get;set;}="";[MaxLength(500)]public string Observaciones{get;set;}="";
}
public sealed class RhSolicitud:RhRegistro{public Guid? JefeUsuarioId{get;set;}public Guid? AprobadorJefeId{get;set;}public DateTimeOffset? FechaJefeUtc{get;set;}[MaxLength(500)]public string ResolucionJefe{get;set;}="";public DateTimeOffset? FechaRhUtc{get;set;}
 public Guid EmpleadoId{get;set;}[MaxLength(30)]public string Tipo{get;set;}="Vacaciones";public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}public decimal Dias{get;set;}
 [MaxLength(500)]public string Motivo{get;set;}="";[MaxLength(20)]public string Estado{get;set;}="Pendiente";public Guid SolicitanteId{get;set;}public Guid? ResolutorId{get;set;}[MaxLength(500)]public string Resolucion{get;set;}="";
}
public sealed class RhVacacionMovimiento:RhRegistro{public Guid EmpleadoId{get;set;}public Guid? SolicitudId{get;set;}public decimal Dias{get;set;}[MaxLength(30)]public string Tipo{get;set;}="Ajuste";[MaxLength(300)]public string Motivo{get;set;}="";public Guid AutorId{get;set;}}
public sealed class RhAsistencia:RhRegistro{public Guid EmpleadoId{get;set;}public DateOnly Fecha{get;set;}public DateTimeOffset Entrada{get;set;}public DateTimeOffset Salida{get;set;}public decimal DescansoMinutos{get;set;}[MaxLength(500)]public string Observaciones{get;set;}="";}
public sealed class RhDocumento:RhRegistro{public Guid EmpleadoId{get;set;}[MaxLength(160)]public string Nombre{get;set;}="";[MaxLength(100)]public string Tipo{get;set;}="";[MaxLength(80)]public string Mime{get;set;}="";public byte[] Contenido{get;set;}=[];public Guid AutorId{get;set;}public DateOnly? Vencimiento{get;set;}}
public sealed class RhVacante:RhRegistro{public Guid PuestoId{get;set;}[MaxLength(160)]public string Titulo{get;set;}="";[MaxLength(2000)]public string Descripcion{get;set;}="";[MaxLength(20)]public string Estado{get;set;}="Abierta";public DateOnly Apertura{get;set;}}
public sealed class RhCandidato:RhRegistro{public Guid VacanteId{get;set;}[MaxLength(200)]public string Nombre{get;set;}="";[MaxLength(160)]public string Correo{get;set;}="";[MaxLength(30)]public string Telefono{get;set;}="";[MaxLength(30)]public string Estado{get;set;}="Postulado";[MaxLength(1000)]public string Observaciones{get;set;}="";}
public sealed class RhDesarrollo:RhRegistro{public Guid EmpleadoId{get;set;}[MaxLength(30)]public string Tipo{get;set;}="Capacitacion";public DateOnly Fecha{get;set;}[MaxLength(160)]public string Titulo{get;set;}="";[MaxLength(2000)]public string Resultado{get;set;}="";public decimal? Puntuacion{get;set;}public Guid AutorId{get;set;}}
public sealed class RhNomina:RhRegistro{[MaxLength(160)]public string Nombre{get;set;}="";[MaxLength(30)]public string Tipo{get;set;}="Sueldos";public DateOnly Desde{get;set;}public DateOnly Hasta{get;set;}[MaxLength(20)]public string Estado{get;set;}="Borrador";public Guid PreparadorId{get;set;}public Guid? AprobadorId{get;set;}[MaxLength(160)]public string ReferenciaPago{get;set;}="";[MaxLength(500)]public string MotivoAnulacion{get;set;}="";}
public sealed class RhNominaDetalle:RhRegistro{
 public Guid NominaId{get;set;}public Guid EmpleadoId{get;set;}[MaxLength(200)]public string NombreEmpleado{get;set;}="";public decimal Dias{get;set;}public decimal Sueldo{get;set;}public decimal Bonificacion{get;set;}public decimal Extras{get;set;}public decimal Descuentos{get;set;}public decimal BaseIgss{get;set;}public decimal IgssLaboral{get;set;}public decimal IgssPatronal{get;set;}public decimal Irtra{get;set;}public decimal Intecap{get;set;}public decimal Isr{get;set;}[MaxLength(10000)]public string ParametrosJson{get;set;}="{}";public decimal Neto{get;set;}public bool Revisado{get;set;}[MaxLength(1000)]public string DetalleCalculo{get;set;}="";
}
public sealed class RhAuditoria:AuditableEntity{public Guid EmpresaId{get;set;}public Guid ActorId{get;set;}public Guid RegistroId{get;set;}[MaxLength(80)]public string Accion{get;set;}="";[MaxLength(500)]public string Motivo{get;set;}="";}

public sealed class RhConfiguracionEmpleado:RhRegistro{
 public Guid EmpleadoId{get;set;}public Guid? UsuarioId{get;set;}public int DiasSemana{get;set;}=62;public decimal HorasDiarias{get;set;}=8;public TimeOnly Entrada{get;set;}=new(8,0);public decimal DescansoMinutos{get;set;}=60;public DateOnly? JornadaAutomaticaDesde{get;set;}public DateOnly? VacacionesAutomaticasDesde{get;set;}public decimal VacacionesAnuales{get;set;}=15;
}
public sealed class RhFeriado:RhRegistro{public DateOnly Fecha{get;set;}[MaxLength(100)]public string Nombre{get;set;}="";public decimal Fraccion{get;set;}=1;}
public sealed class RhHoraExtra:RhRegistro{
 public Guid EmpleadoId{get;set;}public DateOnly Fecha{get;set;}public decimal Horas{get;set;}[MaxLength(500)]public string Motivo{get;set;}="";[MaxLength(20)]public string Estado{get;set;}="Pendiente jefe";public Guid SolicitanteId{get;set;}public Guid? JefeUsuarioId{get;set;}public Guid? AprobadorJefeId{get;set;}public DateTimeOffset? FechaJefeUtc{get;set;}[MaxLength(500)]public string ResolucionJefe{get;set;}="";public Guid? ResolutorId{get;set;}public DateTimeOffset? FechaRhUtc{get;set;}[MaxLength(500)]public string Resolucion{get;set;}="";
}
