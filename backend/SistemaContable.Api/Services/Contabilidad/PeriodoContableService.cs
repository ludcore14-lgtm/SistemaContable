using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Contabilidad;

public sealed class PeriodoContableService(
    ApplicationDbContext dbContext) : IPeriodoContableService
{
    public async Task<IReadOnlyList<PeriodoContableRespuestaDto>> ObtenerTodosAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PeriodosContables
            .AsNoTracking()
            .Where(periodo => periodo.EmpresaId == empresaId)
            .OrderByDescending(periodo => periodo.Anio)
            .ThenByDescending(periodo => periodo.Mes)
            .Select(periodo => Mapear(periodo))
            .ToListAsync(cancellationToken);
    }

    public async Task<PeriodoContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default)
    {
        var periodo = await dbContext.PeriodosContables
            .AsNoTracking()
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == periodoId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        return periodo is null
            ? null
            : Mapear(periodo);
    }

    public async Task<PeriodoContableRespuestaDto> CrearAsync(
        Guid empresaId,
        PeriodoContableCrearDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidarAnioMes(dto.Anio, dto.Mes);

        await ValidarEmpresaAsync(
            empresaId,
            cancellationToken);

        var existe = await dbContext.PeriodosContables
            .AnyAsync(
                periodo =>
                    periodo.EmpresaId == empresaId &&
                    periodo.Anio == dto.Anio &&
                    periodo.Mes == dto.Mes,
                cancellationToken);

        if (existe)
        {
            throw new InvalidOperationException(
                $"Ya existe el período contable {dto.Mes:D2}/{dto.Anio} para esta empresa.");
        }

        var fechaInicio = new DateOnly(
            dto.Anio,
            dto.Mes,
            1);

        var fechaFin = new DateOnly(
            dto.Anio,
            dto.Mes,
            DateTime.DaysInMonth(dto.Anio, dto.Mes));

        var periodo = new PeriodoContable
        {
            EmpresaId = empresaId,
            Anio = dto.Anio,
            Mes = dto.Mes,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            Cerrado = false
        };

        dbContext.PeriodosContables.Add(periodo);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(periodo);
    }

    public async Task<PeriodoContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid periodoId,
        PeriodoContableActualizarDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidarAnioMes(dto.Anio, dto.Mes);

        var periodo = await dbContext.PeriodosContables
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == periodoId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodo is null)
        {
            return null;
        }

        if (periodo.Cerrado)
        {
            throw new InvalidOperationException(
                "No se puede modificar un período contable cerrado.");
        }

        var fechaInicio = new DateOnly(dto.Anio, dto.Mes, 1);
        var fechaFin = new DateOnly(dto.Anio, dto.Mes, DateTime.DaysInMonth(dto.Anio, dto.Mes));
        var cambiaCalendario = periodo.Anio != dto.Anio || periodo.Mes != dto.Mes ||
            periodo.FechaInicio != fechaInicio || periodo.FechaFin != fechaFin;

        if (cambiaCalendario && await dbContext.AsientosContables.AnyAsync(
                asiento => asiento.PeriodoContableId == periodoId,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "No se puede cambiar el año, mes o fechas de un período con asientos asociados, incluidos los anulados.");
        }

        var existeDuplicado = await dbContext.PeriodosContables
            .AnyAsync(
                otroPeriodo =>
                    otroPeriodo.EmpresaId == empresaId &&
                    otroPeriodo.Anio == dto.Anio &&
                    otroPeriodo.Mes == dto.Mes &&
                    otroPeriodo.Id != periodoId,
                cancellationToken);

        if (existeDuplicado)
        {
            throw new InvalidOperationException(
                $"Ya existe el período contable {dto.Mes:D2}/{dto.Anio} para esta empresa.");
        }

        periodo.Anio = dto.Anio;
        periodo.Mes = dto.Mes;

        periodo.FechaInicio = fechaInicio;
        periodo.FechaFin = fechaFin;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Mapear(periodo);
    }

    public async Task<bool> CerrarAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default)
    {
        var periodo = await dbContext.PeriodosContables
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == periodoId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodo is null)
        {
            return false;
        }

        if (periodo.Cerrado)
        {
            return true;
        }

        periodo.Cerrado = true;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> ReabrirAsync(
        Guid empresaId,
        Guid periodoId,
        CancellationToken cancellationToken = default)
    {
        var periodo = await dbContext.PeriodosContables
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == periodoId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodo is null)
        {
            return false;
        }

        if (!periodo.Cerrado)
        {
            return true;
        }

        periodo.Cerrado = false;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task ValidarEmpresaAsync(
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var empresa = await dbContext.Empresas
            .AsNoTracking()
            .FirstOrDefaultAsync(
                empresa => empresa.Id == empresaId,
                cancellationToken);

        if (empresa is null)
        {
            throw new InvalidOperationException(
                "La empresa indicada no existe.");
        }

        if (!empresa.Activa)
        {
            throw new InvalidOperationException(
                "No se pueden crear períodos contables para una empresa inactiva.");
        }
    }

    private static void ValidarAnioMes(
        int anio,
        int mes)
    {
        if (anio < 2000 || anio > 2100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(anio),
                "El año debe estar entre 2000 y 2100.");
        }

        if (mes < 1 || mes > 12)
        {
            throw new ArgumentOutOfRangeException(
                nameof(mes),
                "El mes debe estar entre 1 y 12.");
        }
    }

    private static PeriodoContableRespuestaDto Mapear(
        PeriodoContable periodo)
    {
        return new PeriodoContableRespuestaDto
        {
            Id = periodo.Id,
            EmpresaId = periodo.EmpresaId,
            Anio = periodo.Anio,
            Mes = periodo.Mes,
            FechaInicio = periodo.FechaInicio,
            FechaFin = periodo.FechaFin,
            Cerrado = periodo.Cerrado,
            CreatedAtUtc = periodo.CreatedAtUtc,
            UpdatedAtUtc = periodo.UpdatedAtUtc
        };
    }
}
