using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Contabilidad;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Contabilidad;

public sealed class AsientoContableService(
    ApplicationDbContext dbContext) : IAsientoContableService
{
    public async Task<IReadOnlyList<AsientoContableRespuestaDto>> ObtenerTodosAsync(
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        var asientos = await dbContext.AsientosContables
            .AsNoTracking()
            .Where(asiento => asiento.EmpresaId == empresaId)
            .OrderByDescending(asiento => asiento.Fecha)
            .ThenByDescending(asiento => asiento.Numero)
            .ToListAsync(cancellationToken);

        if (asientos.Count == 0)
        {
            return [];
        }

        var asientoIds = asientos
            .Select(asiento => asiento.Id)
            .ToList();

        var detalles = await dbContext.DetallesAsiento
            .AsNoTracking()
            .Where(detalle => asientoIds.Contains(detalle.AsientoContableId))
            .OrderBy(detalle => detalle.Linea)
            .ToListAsync(cancellationToken);

        return asientos
            .Select(asiento => Mapear(
                asiento,
                detalles
                    .Where(detalle =>
                        detalle.AsientoContableId == asiento.Id)
                    .ToList()))
            .ToList();
    }

    public async Task<AsientoContableRespuestaDto?> ObtenerPorIdAsync(
        Guid empresaId,
        Guid asientoId,
        CancellationToken cancellationToken = default)
    {
        var asiento = await dbContext.AsientosContables
            .AsNoTracking()
            .FirstOrDefaultAsync(
                asiento =>
                    asiento.Id == asientoId &&
                    asiento.EmpresaId == empresaId,
                cancellationToken);

        if (asiento is null)
        {
            return null;
        }

        var detalles = await dbContext.DetallesAsiento
            .AsNoTracking()
            .Where(detalle =>
                detalle.AsientoContableId == asientoId)
            .OrderBy(detalle => detalle.Linea)
            .ToListAsync(cancellationToken);

        return Mapear(asiento, detalles);
    }

    public Task<AsientoContableRespuestaDto> CrearAsync(Guid empresaId, AsientoContableCrearDto dto, CancellationToken cancellationToken = default)
        => CrearCoreAsync(empresaId,dto,false,cancellationToken);

    // Only composite inventory documents may use the integrated inventory account.
    internal Task<AsientoContableRespuestaDto> CrearDocumentoInventarioAsync(Guid empresaId, AsientoContableCrearDto dto, CancellationToken cancellationToken)
    {
        if(dbContext.Database.CurrentTransaction==null) throw new InvalidOperationException("Se requiere una transacción del documento de inventario.");
        return CrearCoreAsync(empresaId,dto,true,cancellationToken);
    }
    private async Task<AsientoContableRespuestaDto> CrearCoreAsync(Guid empresaId, AsientoContableCrearDto dto, bool documentoInventario, CancellationToken cancellationToken)
    {
        await ValidarEmpresaAsync(
            empresaId,
            cancellationToken);

        var periodo = await ObtenerYValidarPeriodoAsync(
            empresaId,
            dto.PeriodoContableId,
            dto.Fecha,
            cancellationToken);

        await ValidarNumeroAsync(
            empresaId,
            dto.Numero,
            null,
            cancellationToken);

        ValidarEncabezado(
            dto.Numero,
            dto.Concepto);

        ValidarLongitudes(dto.Concepto, dto.TipoDocumento, dto.DocumentoReferencia);
        ValidarLongitud(dto.CreatedBy, 100, nameof(dto.CreatedBy));

        await ValidarDetallesAsync(
            empresaId,
            dto.Detalles,
            cancellationToken, documentoInventario);

        var moneda = dto.Moneda ?? "GTQ";
        var convertidos = MonedaAsiento.Convertir(moneda, dto.TipoCambio, dto.Fecha, dto.FechaTipoCambio, dto.FuenteTipoCambio, dto.Detalles);
        await ValidarDetallesAsync(empresaId, convertidos, cancellationToken, documentoInventario);

        var asiento = new AsientoContable
        {
            EmpresaId = empresaId,
            PeriodoContableId = periodo.Id,
            Fecha = dto.Fecha,
            Numero = dto.Numero,
            Concepto = dto.Concepto.Trim(),
            TipoDocumento = NormalizarTexto(dto.TipoDocumento),
            DocumentoReferencia = NormalizarTexto(dto.DocumentoReferencia),
            CreatedBy = NormalizarTexto(dto.CreatedBy),
            Moneda = moneda, TipoCambio = dto.TipoCambio,
            FechaTipoCambio = moneda == "USD" ? dto.FechaTipoCambio : dto.Fecha,
            FuenteTipoCambio = moneda == "USD" ? dto.FuenteTipoCambio.Trim() : "Moneda base"
        };

        dbContext.AsientosContables.Add(asiento);

        for (var indice = 0; indice < dto.Detalles.Count; indice++)
        {
            var detalleDto = dto.Detalles[indice];

            var detalle = new DetalleAsiento
            {
                AsientoContableId = asiento.Id,
                CuentaContableId = detalleDto.CuentaContableId,
                Linea = indice + 1,
                Descripcion = NormalizarTexto(detalleDto.Descripcion),
                DebeOriginal = detalleDto.Debe, HaberOriginal = detalleDto.Haber,
                Debe = convertidos[indice].Debe,
                Haber = convertidos[indice].Haber
            };

            dbContext.DetallesAsiento.Add(detalle);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerPorIdAsync(
                   empresaId,
                   asiento.Id,
                   cancellationToken)
               ?? throw new InvalidOperationException(
                   "No fue posible recuperar el asiento contable creado.");
    }

    public async Task<AsientoContableRespuestaDto?> ActualizarAsync(
        Guid empresaId,
        Guid asientoId,
        AsientoContableActualizarDto dto,
        CancellationToken cancellationToken = default)
    {
        if (await (from r in dbContext.ReservasConciliacion join d in dbContext.DetallesAsiento on r.DetalleAsientoId equals d.Id join c in dbContext.ConciliacionesBancarias on r.ConciliacionId equals c.Id where c.EmpresaId == empresaId && d.AsientoContableId == asientoId select r.Id).AnyAsync(cancellationToken))
            throw new InvalidOperationException("El asiento tiene movimientos vinculados a una conciliación bancaria. Retira primero las coincidencias de un borrador; si está cerrada, reábrela con autorización.");

        await ValidarEmpresaAsync(empresaId, cancellationToken);
        
        var asiento = await dbContext.AsientosContables
            .FirstOrDefaultAsync(
                asiento =>
                    asiento.Id == asientoId &&
                    asiento.EmpresaId == empresaId,
                cancellationToken);

        if (asiento is null)
        {
            return null;
        }

        if (asiento.Moneda == "USD" && dto.Moneda == null)
            throw new ArgumentException("Para modificar un asiento USD debes indicar explícitamente su moneda, tasa e importes originales.");

        if (await dbContext.Set<EduCargo>().AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.Set<EduPago>().AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.OperacionesContablesActivos.AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.OrdenesProduccion.AnyAsync(x=>x.AsientoId==asiento.Id, cancellationToken) || await dbContext.LiquidacionesTarjeta.AnyAsync(x=>x.AsientoId==asiento.Id, cancellationToken) || await dbContext.AnticiposProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.AplicacionesAnticipoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.ReversionesAnticipoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.AsientosInventario.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.FacturasCompra.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.PagosProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.NotasCreditoCompra.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.ReversionesPagoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken))
            throw new InvalidOperationException("Este asiento está vinculado a inventario o compras. Se corrige mediante el documento de origen, no editando o anulando el asiento manualmente.");

        if (asiento.Anulado)
        {
            throw new InvalidOperationException(
                "No se puede modificar un asiento contable anulado.");
        }

        var periodoActual = await dbContext.PeriodosContables
            .AsNoTracking()
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == asiento.PeriodoContableId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodoActual is null)
        {
            throw new InvalidOperationException(
                "El período contable actual del asiento no existe.");
        }

        if (periodoActual.Cerrado)
        {
            throw new InvalidOperationException(
                "No se puede modificar un asiento perteneciente a un período cerrado.");
        }

        var nuevoPeriodo = await ObtenerYValidarPeriodoAsync(
            empresaId,
            dto.PeriodoContableId,
            dto.Fecha,
            cancellationToken);

        await ValidarNumeroAsync(
            empresaId,
            dto.Numero,
            asientoId,
            cancellationToken);

        ValidarEncabezado(
            dto.Numero,
            dto.Concepto);

        await ValidarDetallesAsync(
            empresaId,
            dto.Detalles,
            cancellationToken);

        var moneda = dto.Moneda ?? "GTQ";
        var convertidos = MonedaAsiento.Convertir(moneda, dto.TipoCambio, dto.Fecha, dto.FechaTipoCambio, dto.FuenteTipoCambio, dto.Detalles);
        await ValidarDetallesAsync(empresaId, convertidos, cancellationToken);

        ValidarLongitudes(dto.Concepto, dto.TipoDocumento, dto.DocumentoReferencia);

        asiento.Moneda = moneda; asiento.TipoCambio = dto.TipoCambio;
        asiento.FechaTipoCambio = moneda == "USD" ? dto.FechaTipoCambio : dto.Fecha;
        asiento.FuenteTipoCambio = moneda == "USD" ? dto.FuenteTipoCambio.Trim() : "Moneda base";
        asiento.PeriodoContableId = nuevoPeriodo.Id;
        asiento.Fecha = dto.Fecha;
        asiento.Numero = dto.Numero;
        asiento.Concepto = dto.Concepto.Trim();
        asiento.TipoDocumento = NormalizarTexto(dto.TipoDocumento);
        asiento.DocumentoReferencia = NormalizarTexto(dto.DocumentoReferencia);

        var detallesActuales = await dbContext.DetallesAsiento
            .Where(detalle =>
                detalle.AsientoContableId == asientoId)
            .ToListAsync(cancellationToken);

        dbContext.DetallesAsiento.RemoveRange(
            detallesActuales);

        for (var indice = 0; indice < dto.Detalles.Count; indice++)
        {
            var detalleDto = dto.Detalles[indice];

            var detalle = new DetalleAsiento
            {
                AsientoContableId = asiento.Id,
                CuentaContableId = detalleDto.CuentaContableId,
                Linea = indice + 1,
                Descripcion = NormalizarTexto(detalleDto.Descripcion),
                DebeOriginal = detalleDto.Debe, HaberOriginal = detalleDto.Haber,
                Debe = convertidos[indice].Debe,
                Haber = convertidos[indice].Haber
            };

            dbContext.DetallesAsiento.Add(detalle);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerPorIdAsync(
            empresaId,
            asiento.Id,
            cancellationToken);
    }

    public async Task<AsientoContableRespuestaDto?> AnularAsync(
        Guid empresaId,
        Guid asientoId,
        AsientoContableAnularDto dto,
        CancellationToken cancellationToken = default)
    {
        if (await (from r in dbContext.ReservasConciliacion join d in dbContext.DetallesAsiento on r.DetalleAsientoId equals d.Id join c in dbContext.ConciliacionesBancarias on r.ConciliacionId equals c.Id where c.EmpresaId == empresaId && d.AsientoContableId == asientoId select r.Id).AnyAsync(cancellationToken))
            throw new InvalidOperationException("El asiento tiene movimientos vinculados a una conciliación bancaria. Retira primero las coincidencias de un borrador; si está cerrada, reábrela con autorización.");

        await ValidarEmpresaAsync(
            empresaId,
            cancellationToken);

        var asiento = await dbContext.AsientosContables
            .FirstOrDefaultAsync(
                asiento =>
                    asiento.Id == asientoId &&
                    asiento.EmpresaId == empresaId,
                cancellationToken);

        if (asiento is null)
        {
            return null;
        }

        if (await dbContext.Set<EduCargo>().AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.Set<EduPago>().AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.OperacionesContablesActivos.AnyAsync(x=>x.AsientoId==asiento.Id,cancellationToken) || await dbContext.OrdenesProduccion.AnyAsync(x=>x.AsientoId==asiento.Id, cancellationToken) || await dbContext.LiquidacionesTarjeta.AnyAsync(x=>x.AsientoId==asiento.Id, cancellationToken) || await dbContext.AnticiposProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.AplicacionesAnticipoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.ReversionesAnticipoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.AsientosInventario.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.FacturasCompra.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.PagosProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.NotasCreditoCompra.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken) || await dbContext.ReversionesPagoProveedor.AnyAsync(x => x.AsientoId == asiento.Id, cancellationToken))
            throw new InvalidOperationException("Este asiento está vinculado a inventario o compras. Se corrige mediante el documento de origen, no editando o anulando el asiento manualmente.");

        if (asiento.Anulado)
        {
            throw new InvalidOperationException(
                "El asiento contable ya se encuentra anulado.");
        }

        var periodo = await dbContext.PeriodosContables
            .AsNoTracking()
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == asiento.PeriodoContableId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodo is null)
        {
            throw new InvalidOperationException(
                "El período contable del asiento no existe.");
        }

        if (periodo.Cerrado)
        {
            throw new InvalidOperationException(
                "No se puede anular un asiento perteneciente a un período cerrado.");
        }

        if (string.IsNullOrWhiteSpace(dto.MotivoAnulacion))
        {
            throw new ArgumentException(
                "El motivo de anulación es obligatorio.",
                nameof(dto.MotivoAnulacion));
        }

        if (string.IsNullOrWhiteSpace(dto.AnuladoPor))
        {
            throw new ArgumentException(
                "El usuario que realiza la anulación es obligatorio.",
                nameof(dto.AnuladoPor));
        }

        asiento.Anulado = true;
        asiento.FechaAnulacionUtc = DateTimeOffset.UtcNow;
        asiento.AnuladoPor = dto.AnuladoPor.Trim();
        asiento.MotivoAnulacion = dto.MotivoAnulacion.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);

        return await ObtenerPorIdAsync(
            empresaId,
            asiento.Id,
            cancellationToken);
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
                "No se pueden registrar asientos para una empresa inactiva.");
        }
    }

    private async Task<PeriodoContable> ObtenerYValidarPeriodoAsync(
        Guid empresaId,
        Guid periodoContableId,
        DateOnly fecha,
        CancellationToken cancellationToken)
    {
        var periodo = await dbContext.PeriodosContables
            .AsNoTracking()
            .FirstOrDefaultAsync(
                periodo =>
                    periodo.Id == periodoContableId &&
                    periodo.EmpresaId == empresaId,
                cancellationToken);

        if (periodo is null)
        {
            throw new InvalidOperationException(
                "El período contable indicado no existe o no pertenece a la empresa.");
        }

        if (periodo.Cerrado)
        {
            throw new InvalidOperationException(
                "No se pueden registrar movimientos en un período contable cerrado.");
        }

        if (fecha < periodo.FechaInicio ||
            fecha > periodo.FechaFin)
        {
            throw new InvalidOperationException(
                $"La fecha del asiento debe estar entre {periodo.FechaInicio:yyyy-MM-dd} y {periodo.FechaFin:yyyy-MM-dd}.");
        }

        return periodo;
    }

    private async Task ValidarNumeroAsync(
        Guid empresaId,
        int numero,
        Guid? asientoIdExcluir,
        CancellationToken cancellationToken)
    {
        if (numero <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numero),
                "El número del asiento debe ser mayor que cero.");
        }

        var existe = await dbContext.AsientosContables
            .AnyAsync(
                asiento =>
                    asiento.EmpresaId == empresaId &&
                    asiento.Numero == numero &&
                    (!asientoIdExcluir.HasValue ||
                     asiento.Id != asientoIdExcluir.Value),
                cancellationToken);

        if (existe)
        {
            throw new InvalidOperationException(
                $"Ya existe el asiento número {numero} para esta empresa.");
        }
    }

    private static void ValidarEncabezado(
        int numero,
        string concepto)
    {
        if (numero <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numero),
                "El número del asiento debe ser mayor que cero.");
        }

        if (string.IsNullOrWhiteSpace(concepto))
        {
            throw new ArgumentException(
                "El concepto del asiento es obligatorio.",
                nameof(concepto));
        }
    }

    private async Task ValidarDetallesAsync(
        Guid empresaId,
        IReadOnlyCollection<DetalleAsientoCrearDto> detalles,
        CancellationToken cancellationToken, bool documentoInventario=false)
    {
        if (detalles is null || detalles.Count < 2)
        {
            throw new ArgumentException(
                "El asiento contable debe contener al menos dos líneas.");
        }

        foreach (var detalle in detalles)
        {
            if (detalle is null)
            {
                throw new ArgumentException("Las líneas del asiento no pueden ser nulas.");
            }

            ValidarLongitud(detalle.Descripcion, 300, nameof(detalle.Descripcion));
            ValidarImporte(detalle.Debe, nameof(detalle.Debe));
            ValidarImporte(detalle.Haber, nameof(detalle.Haber));

            if (detalle.CuentaContableId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Todas las líneas deben indicar una cuenta contable.");
            }

            if (detalle.Debe > 0 && detalle.Haber > 0)
            {
                throw new ArgumentException(
                    "Una línea no puede tener valores simultáneamente en Debe y Haber.");
            }

            if (detalle.Debe == 0 && detalle.Haber == 0)
            {
                throw new ArgumentException(
                    "Cada línea debe contener un valor en Debe o Haber.");
            }
        }

        var totalDebe = detalles.Sum(
            detalle => detalle.Debe);

        var totalHaber = detalles.Sum(
            detalle => detalle.Haber);

        if (totalDebe <= 0 || totalHaber <= 0)
        {
            throw new ArgumentException(
                "El asiento debe contener movimientos tanto en Debe como en Haber.");
        }

        if (totalDebe != totalHaber)
        {
            throw new InvalidOperationException(
                $"El asiento no está cuadrado. Total Debe: {totalDebe:N2}. Total Haber: {totalHaber:N2}.");
        }

        var cuentasIds = detalles
            .Select(detalle => detalle.CuentaContableId)
            .Distinct()
            .ToList();

        if (!documentoInventario && await dbContext.IntegracionesInventario.AnyAsync(x => x.EmpresaId == empresaId && cuentasIds.Contains(x.InventarioId), cancellationToken))
            throw new InvalidOperationException("La cuenta de inventario está integrada. Sus importes deben registrarse mediante documentos de inventario.");
        var cuentas = await dbContext.CuentasContables
            .AsNoTracking()
            .Where(cuenta =>
                cuentasIds.Contains(cuenta.Id))
            .ToListAsync(cancellationToken);

        if (cuentas.Count != cuentasIds.Count)
        {
            throw new InvalidOperationException(
                "Una o más cuentas contables indicadas no existen.");
        }

        var cuentaOtraEmpresa = cuentas
            .FirstOrDefault(cuenta =>
                cuenta.EmpresaId != empresaId);

        if (cuentaOtraEmpresa is not null)
        {
            throw new InvalidOperationException(
                $"La cuenta {cuentaOtraEmpresa.Codigo} no pertenece a la empresa del asiento.");
        }

        var cuentaInactiva = cuentas
            .FirstOrDefault(cuenta =>
                !cuenta.Activa);

        if (cuentaInactiva is not null)
        {
            throw new InvalidOperationException(
                $"La cuenta {cuentaInactiva.Codigo} está inactiva y no puede utilizarse en el asiento.");
        }

        var cuentasConHijosIds = await dbContext.CuentasContables
            .AsNoTracking()
            .Where(cuenta =>
                cuenta.CuentaPadreId.HasValue &&
                cuentasIds.Contains(cuenta.CuentaPadreId.Value))
            .Select(cuenta => cuenta.CuentaPadreId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var cuentaAgrupadora = cuentas
            .FirstOrDefault(cuenta =>
                cuentasConHijosIds.Contains(cuenta.Id));

        if (cuentaAgrupadora is not null)
        {
            throw new InvalidOperationException(
                $"La cuenta {cuentaAgrupadora.Codigo} - {cuentaAgrupadora.Nombre} es una cuenta agrupadora y no puede recibir movimientos directamente.");
        }
    }

    private static void ValidarImporte(decimal importe, string nombre)
    {
        // Coincide con decimal(18,2) en ApplicationDbContext y las migraciones.
        if (importe > 9999999999999999.99m || importe < 0)
        {
            throw new ArgumentException(
                "Los valores Debe y Haber deben estar entre 0 y 9999999999999999.99.", nombre);
        }

        if (decimal.Round(importe, 2) != importe)
        {
            throw new ArgumentException(
                "Los valores Debe y Haber deben tener como máximo dos decimales, sin redondeo automático.", nombre);
        }
    }

    private static void ValidarLongitudes(string concepto, string? tipoDocumento, string? documentoReferencia)
    {
        ValidarLongitud(concepto, 500, nameof(concepto));
        ValidarLongitud(tipoDocumento, 50, nameof(tipoDocumento));
        ValidarLongitud(documentoReferencia, 100, nameof(documentoReferencia));
    }

    private static void ValidarLongitud(string? valor, int maximo, string nombre)
    {
        if (NormalizarTexto(valor)?.Length > maximo)
        {
            throw new ArgumentException($"El campo {nombre} no puede exceder los {maximo} caracteres.", nombre);
        }
    }

    private static string? NormalizarTexto(
        string? valor)
    {
        return string.IsNullOrWhiteSpace(valor)
            ? null
            : valor.Trim();
    }

    private static AsientoContableRespuestaDto Mapear(
        AsientoContable asiento,
        IReadOnlyCollection<DetalleAsiento> detalles)
    {
        return new AsientoContableRespuestaDto
        {
            Id = asiento.Id,
            Moneda = asiento.Moneda, TipoCambio = asiento.TipoCambio, FechaTipoCambio = asiento.FechaTipoCambio, FuenteTipoCambio = asiento.FuenteTipoCambio,
            EmpresaId = asiento.EmpresaId,
            PeriodoContableId = asiento.PeriodoContableId,
            Fecha = asiento.Fecha,
            Numero = asiento.Numero,
            Concepto = asiento.Concepto,
            TipoDocumento = asiento.TipoDocumento,
            DocumentoReferencia = asiento.DocumentoReferencia,
            CreatedBy = asiento.CreatedBy,
            CreatedAtUtc = asiento.CreatedAtUtc,
            UpdatedAtUtc = asiento.UpdatedAtUtc,
            Anulado = asiento.Anulado,
            FechaAnulacionUtc = asiento.FechaAnulacionUtc,
            AnuladoPor = asiento.AnuladoPor,
            MotivoAnulacion = asiento.MotivoAnulacion,
            Detalles = detalles
                .OrderBy(detalle => detalle.Linea)
                .Select(detalle =>
                    new DetalleAsientoRespuestaDto
                    {
                        Id = detalle.Id,
                        AsientoContableId = detalle.AsientoContableId,
                        CuentaContableId = detalle.CuentaContableId,
                        Linea = detalle.Linea,
                        Descripcion = detalle.Descripcion,
                        DebeOriginal = detalle.DebeOriginal, HaberOriginal = detalle.HaberOriginal,
                        Debe = detalle.Debe,
                        Haber = detalle.Haber
                    })
                .ToList()
        };
    }
}
