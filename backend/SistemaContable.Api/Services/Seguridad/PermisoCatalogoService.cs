using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Seguridad;

public sealed class PermisoCatalogoService : IPermisoCatalogoService
{
    private readonly ApplicationDbContext _dbContext;

    public PermisoCatalogoService(
        ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SincronizarAsync(
        CancellationToken cancellationToken = default)
    {
        var permisosExistentes = await _dbContext.Permisos
            .ToDictionaryAsync(
                x => x.Codigo,
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        foreach (var definicion in CatalogoPermisos.Todos)
        {
            if (!permisosExistentes.TryGetValue(
                    definicion.Codigo,
                    out var permiso))
            {
                permiso = new Permiso
                {
                    Id = Guid.NewGuid(),
                    Codigo = definicion.Codigo,
                    Nombre = definicion.Nombre,
                    Modulo = definicion.Modulo,
                    Descripcion = definicion.Descripcion,
                    Activo = true
                };

                _dbContext.Permisos.Add(permiso);

                permisosExistentes[definicion.Codigo] = permiso;

                continue;
            }

            permiso.Nombre = definicion.Nombre;
            permiso.Modulo = definicion.Modulo;
            permiso.Descripcion = definicion.Descripcion;

            // Si el permiso sigue formando parte del catálogo oficial,
            // debe permanecer activo.
            permiso.Activo = true;
        }

        foreach(var empresa in await _dbContext.Empresas.Where(x=>x.Activa).Select(x=>x.Id).ToListAsync(cancellationToken)){
            if(await _dbContext.Roles.AnyAsync(x=>x.EmpresaId==empresa&&x.Nombre=="Óptica",cancellationToken))continue;
            var rol=new Rol{EmpresaId=empresa,Nombre="Óptica",Descripcion="Acceso al campo graduación y lentes",Activo=true};
            _dbContext.Roles.Add(rol);
            _dbContext.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisosExistentes[CatalogoPermisos.ConsultasOptica].Id});
        }
        foreach(var empresa in await _dbContext.Empresas.Where(x=>x.Activa).Select(x=>x.Id).ToListAsync(cancellationToken)){
            if(await _dbContext.Roles.AnyAsync(x=>x.EmpresaId==empresa&&x.Nombre=="Médicos",cancellationToken))continue;
            var rol=new Rol{EmpresaId=empresa,Nombre="Médicos",Descripcion="Pacientes, consultas médicas, mediciones e IMC",Activo=true};
            _dbContext.Roles.Add(rol);
            foreach(var codigo in new[]{CatalogoPermisos.ConsultasVer,CatalogoPermisos.ConsultasEditar,CatalogoPermisos.ConsultasMedicos})
                _dbContext.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisosExistentes[codigo].Id});
        }
        foreach(var empresa in await _dbContext.Empresas.Where(x=>x.Activa).Select(x=>x.Id).ToListAsync(cancellationToken)){
            foreach(var nombre in new[]{"Recursos Humanos","RH · Aprobaciones"}){
                if(await _dbContext.Roles.AnyAsync(x=>x.EmpresaId==empresa&&x.Nombre==nombre,cancellationToken))continue;
                var rol=new Rol{EmpresaId=empresa,Nombre=nombre,Descripcion=nombre=="Recursos Humanos"?"Gestión de personal, contratos, expedientes y preparación de nómina; sin aprobación de nómina.":"Consulta y aprobación de solicitudes y nómina; sin edición de expedientes.",Activo=true};_dbContext.Roles.Add(rol);
                var codigos=nombre=="Recursos Humanos"?CatalogoPermisos.Todos.Where(x=>x.Codigo.StartsWith("rh.")&&x.Codigo!="rh.nomina.aprobar").Select(x=>x.Codigo):new[]{"rh.solicitudes.ver","rh.solicitudes.aprobar","rh.nomina.ver","rh.nomina.aprobar"};
                foreach(var codigo in codigos)_dbContext.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisosExistentes[codigo].Id});
            }
        }
        foreach(var empresa in await _dbContext.Empresas.Where(x=>x.Activa).Select(x=>x.Id).ToListAsync(cancellationToken))foreach(var nombre in new[]{"RH · Colaborador","RH · Jefe de área"}){
            if(await _dbContext.Roles.AnyAsync(x=>x.EmpresaId==empresa&&x.Nombre==nombre,cancellationToken))continue;
            var rol=new Rol{EmpresaId=empresa,Nombre=nombre,Descripcion="Portal de solicitudes personales"+(nombre.EndsWith("área")?" y primera autorización del área.":"."),Activo=true};_dbContext.Roles.Add(rol);
            foreach(var codigo in nombre.EndsWith("área")?new[]{"rh.portal","rh.jefe"}:new[]{"rh.portal"})_dbContext.RolPermisos.Add(new RolPermiso{RolId=rol.Id,PermisoId=permisosExistentes[codigo].Id});
        }
        foreach (var empresa in await _dbContext.Empresas.Where(x => x.Activa).Select(x => x.Id).ToListAsync(cancellationToken))
        {
            var rol = await _dbContext.Roles.SingleOrDefaultAsync(x => x.EmpresaId == empresa && x.Nombre == "Cajero POS", cancellationToken);
            if (rol == null)
            {
                rol = new Rol { EmpresaId = empresa, Nombre = "Cajero POS", Descripcion = "Acceso limitado a ventas de contado desde el punto de venta.", Activo = true };
                _dbContext.Roles.Add(rol);
            }
            var permisoPos = permisosExistentes[CatalogoPermisos.PuntoVentaUsar];
            if (!await _dbContext.RolPermisos.AnyAsync(x => x.RolId == rol.Id && x.PermisoId == permisoPos.Id, cancellationToken))
                _dbContext.RolPermisos.Add(new RolPermiso { RolId = rol.Id, PermisoId = permisoPos.Id });
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
