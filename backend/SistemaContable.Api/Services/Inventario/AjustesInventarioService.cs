using System.Data;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Inventario;

public sealed class AjustesInventarioService(ApplicationDbContext db, ValoracionInventarioService valoracion)
{
    private const decimal Maximo = 999999999.9999m;

    public async Task<MovimientoInventario> RegistrarAsync(
        Guid empresaId,
        Guid usuarioId,
        AjusteInventarioRequest input,
        CancellationToken ct)
    {
        if (input.SolicitudId == Guid.Empty)
            throw new ArgumentException(
                "La solicitud del ajuste no es válida.");

        if (input.ArticuloId == Guid.Empty)
            throw new ArgumentException(
                "Selecciona un artículo.");

        if (input.BodegaId == Guid.Empty)
            throw new ArgumentException(
                "Selecciona una bodega.");

        if (input.CantidadNueva < 0 ||
            input.CantidadNueva > Maximo ||
            decimal.Round(input.CantidadNueva, 4) != input.CantidadNueva)
        {
            throw new ArgumentException(
                "La nueva existencia debe estar entre 0 y 999999999.9999 y tener como máximo cuatro decimales.");
        }

        var motivo = input.Motivo?.Trim() ?? "";
        var referencia = input.Referencia?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(motivo) ||
            motivo.Length > 300 ||
            referencia.Length > 100)
        {
            throw new ArgumentException(
                "Indica un motivo de hasta 300 caracteres y una referencia de hasta 100.");
        }

        await using var tx = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            ct);

        // Utilizamos el mismo bloqueo que los movimientos normales.
        // De esta forma un ajuste y un movimiento normal no pueden
        // modificar simultáneamente las existencias de la empresa.
        var recurso = "inventario-movimientos-" + empresaId;

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;",
            ct);

        // Idempotencia: evita duplicar el ajuste por doble clic,
        // reintentos del navegador o problemas de comunicación.
        var previo = await db.MovimientosInventario
            .SingleOrDefaultAsync(
                x => x.EmpresaId == empresaId &&
                     x.SolicitudId == input.SolicitudId,
                ct);

        if (previo is not null)
        {
            if (!previo.EsAjuste ||
                previo.Tipo is not ("Entrada" or "Salida") ||
                (previo.Tipo == "Entrada" ? previo.SaldoDestino : previo.SaldoOrigen) != input.CantidadNueva ||
                previo.UsuarioId != usuarioId ||
                previo.ArticuloId != input.ArticuloId ||
                (previo.BodegaOrigenId != input.BodegaId &&
                 previo.BodegaDestinoId != input.BodegaId) ||
                previo.Motivo != motivo ||
                previo.Referencia != referencia)
            {
                throw new InvalidOperationException(
                    "Esta solicitud ya se utilizó con otros datos. Recarga el formulario.");
            }

            await valoracion.ValidarReintentoAsync(previo.Id, input.Costo, ct);
            await tx.CommitAsync(ct);
            return previo;
        }

        if (!await db.Empresas.AnyAsync(
                x => x.Id == empresaId && x.Activa,
                ct))
        {
            throw new InvalidOperationException(
                "La empresa no está activa.");
        }

        var usuario = await db.Usuarios.SingleOrDefaultAsync(
            x => x.Id == usuarioId && x.Activo,
            ct)
            ?? throw new InvalidOperationException(
                "El usuario no está activo.");

        var articulo = await db.Articulos.SingleOrDefaultAsync(
            x => x.Id == input.ArticuloId &&
                 x.EmpresaId == empresaId &&
                 x.Activo,
            ct)
            ?? throw new InvalidOperationException(
                "El artículo debe estar activo y pertenecer a la empresa.");

        var unidad = await db.UnidadesMedida.SingleOrDefaultAsync(
            x => x.Id == articulo.UnidadMedidaId &&
                 x.EmpresaId == empresaId &&
                 x.Activo,
            ct)
            ?? throw new InvalidOperationException(
                "La unidad de medida debe estar activa y pertenecer a la empresa.");

        if(articulo.TipoProducto=="Servicio")throw new InvalidOperationException("Los servicios no admiten ajustes de inventario.");
        if (!CatalogoInventarioService.TipoProductoValido(
                articulo.TipoProducto))
        {
            throw new InvalidOperationException(
                "Completa el tipo de producto antes de realizar ajustes.");
        }

        var bodega = await db.Bodegas.SingleOrDefaultAsync(
            x => x.Id == input.BodegaId &&
                 x.EmpresaId == empresaId &&
                 x.Activo,
            ct)
            ?? throw new InvalidOperationException(
                "La bodega debe estar activa y pertenecer a la empresa.");

        var existencia = await db.ExistenciasInventario
            .SingleOrDefaultAsync(
                x => x.EmpresaId == empresaId &&
                     x.ArticuloId == input.ArticuloId &&
                     x.BodegaId == input.BodegaId,
                ct);

        if (existencia is null)
        {
            existencia = new ExistenciaInventario
            {
                EmpresaId = empresaId,
                ArticuloId = input.ArticuloId,
                BodegaId = input.BodegaId,
                Cantidad = 0
            };

            db.ExistenciasInventario.Add(existencia);
        }

        var cantidadAnterior = existencia.Cantidad;

        if (cantidadAnterior == input.CantidadNueva)
        {
            throw new InvalidOperationException(
                "La nueva existencia es igual a la existencia actual. No hay ningún ajuste que registrar.");
        }

        // Una unidad que no permite decimales siempre debe quedar
        // con una existencia entera después del ajuste.
        //
        // Esto permite corregir saldos heredados como 4.9999 -> 5,
        // pero impide crear un nuevo saldo inválido como 5 -> 5.5.
        if (!unidad.PermiteDecimales &&
            decimal.Truncate(input.CantidadNueva) != input.CantidadNueva)
        {
            throw new ArgumentException(
                $"La unidad de medida {unidad.Nombre} no permite cantidades decimales. El ajuste debe dejar una existencia entera.");
        }

        var diferencia = input.CantidadNueva - cantidadAnterior;
        var cantidadMovimiento = Math.Abs(diferencia);

        if (cantidadMovimiento <= 0 ||
            cantidadMovimiento > Maximo ||
            decimal.Round(cantidadMovimiento, 4) != cantidadMovimiento)
        {
            throw new InvalidOperationException(
                "La diferencia del ajuste no es válida.");
        }

        var esEntrada = diferencia > 0;

        if(diferencia<0)await ReservasVenta.Validar(db,empresaId,input.BodegaId,[(input.ArticuloId,-diferencia)],ct);
        existencia.Cantidad = input.CantidadNueva;

        if (!await db.ArticulosBodegas.AnyAsync(
                x => x.EmpresaId == empresaId &&
                     x.ArticuloId == input.ArticuloId &&
                     x.BodegaId == input.BodegaId,
                ct))
        {
            db.ArticulosBodegas.Add(new ArticuloBodega
            {
                EmpresaId = empresaId,
                ArticuloId = input.ArticuloId,
                BodegaId = input.BodegaId
            });
        }

        var movimiento = new MovimientoInventario
        {
            EmpresaId = empresaId,
            SolicitudId = input.SolicitudId,

            // Conservamos los tipos físicos existentes para no romper
            // las restricciones de la tabla.
            Tipo = esEntrada ? "Entrada" : "Salida",

            EsAjuste = true,
            ArticuloId = input.ArticuloId,

            BodegaOrigenId = esEntrada
                ? null
                : input.BodegaId,

            BodegaDestinoId = esEntrada
                ? input.BodegaId
                : null,

            Cantidad = cantidadMovimiento,

            SaldoOrigen = esEntrada
                ? null
                : input.CantidadNueva,

            SaldoDestino = esEntrada
                ? input.CantidadNueva
                : null,

            Motivo = motivo,
            Referencia = referencia,
            UsuarioId = usuarioId,
            UsuarioNombre = usuario.NombreUsuario
        };

        await valoracion.AplicarAsync(movimiento, input.Costo, ct);
        db.MovimientosInventario.Add(movimiento);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return movimiento;
    }

public async Task<MovimientoInventario> CorreccionEntreBodegasAsync(
    Guid empresaId,
    Guid usuarioId,
    CorreccionBodegasInventarioRequest input,
    CancellationToken ct)
{
    if (input.SolicitudId == Guid.Empty)
        throw new ArgumentException(
            "La solicitud de la corrección no es válida.");

    if (input.ArticuloId == Guid.Empty)
        throw new ArgumentException(
            "Selecciona un artículo.");

    if (input.BodegaOrigenId == Guid.Empty ||
        input.BodegaDestinoId == Guid.Empty)
    {
        throw new ArgumentException(
            "Selecciona la bodega de origen y la bodega de destino.");
    }

    if (input.BodegaOrigenId == input.BodegaDestinoId)
        throw new ArgumentException(
            "La bodega de origen y la bodega de destino deben ser diferentes.");

    if (input.Cantidad <= 0 ||
        input.Cantidad > Maximo ||
        decimal.Round(input.Cantidad, 4) != input.Cantidad)
    {
        throw new ArgumentException(
            "La cantidad debe ser mayor que cero, no superar 999999999.9999 y tener como máximo cuatro decimales.");
    }

    var motivo = input.Motivo?.Trim() ?? "";
    var referencia = input.Referencia?.Trim() ?? "";

    if (string.IsNullOrWhiteSpace(motivo) ||
        motivo.Length > 300 ||
        referencia.Length > 100)
    {
        throw new ArgumentException(
            "Indica un motivo de hasta 300 caracteres y una referencia de hasta 100.");
    }

    await using var tx = await db.Database.BeginTransactionAsync(
        IsolationLevel.Serializable,
        ct);

    // Mismo bloqueo utilizado por los movimientos normales.
    // Evita que un movimiento y una corrección modifiquen
    // simultáneamente las existencias de la empresa.
    var recurso = "inventario-movimientos-" + empresaId;

    await db.Database.ExecuteSqlInterpolatedAsync(
        $"DECLARE @r int; EXEC @r = sys.sp_getapplock @Resource={recurso}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=10000; IF @r < 0 THROW 51000, 'Inventario ocupado', 1;",
        ct);

    // Idempotencia por SolicitudId.
    var previo = await db.MovimientosInventario
        .SingleOrDefaultAsync(
            x => x.EmpresaId == empresaId &&
                 x.SolicitudId == input.SolicitudId,
            ct);

    if (previo is not null)
    {
        if (!previo.EsAjuste ||
            previo.Tipo != "Traslado" ||
            previo.UsuarioId != usuarioId ||
            previo.ArticuloId != input.ArticuloId ||
            previo.BodegaOrigenId != input.BodegaOrigenId ||
            previo.BodegaDestinoId != input.BodegaDestinoId ||
            previo.Cantidad != input.Cantidad ||
            previo.Motivo != motivo ||
            previo.Referencia != referencia)
        {
            throw new InvalidOperationException(
                "Esta solicitud ya se utilizó con otros datos. Recarga el formulario.");
        }

        await tx.CommitAsync(ct);
        return previo;
    }

    if (!await db.Empresas.AnyAsync(
            x => x.Id == empresaId && x.Activa,
            ct))
    {
        throw new InvalidOperationException(
            "La empresa no está activa.");
    }

    var usuario = await db.Usuarios.SingleOrDefaultAsync(
        x => x.Id == usuarioId && x.Activo,
        ct)
        ?? throw new InvalidOperationException(
            "El usuario no está activo.");

    var articulo = await db.Articulos.SingleOrDefaultAsync(
        x => x.Id == input.ArticuloId &&
             x.EmpresaId == empresaId &&
             x.Activo,
        ct)
        ?? throw new InvalidOperationException(
            "El artículo debe estar activo y pertenecer a la empresa.");

    var unidad = await db.UnidadesMedida.SingleOrDefaultAsync(
        x => x.Id == articulo.UnidadMedidaId &&
             x.EmpresaId == empresaId &&
             x.Activo,
        ct)
        ?? throw new InvalidOperationException(
            "La unidad de medida debe estar activa y pertenecer a la empresa.");

    if(articulo.TipoProducto=="Servicio")throw new InvalidOperationException("Los servicios no admiten ajustes de inventario.");
        if (!CatalogoInventarioService.TipoProductoValido(
            articulo.TipoProducto))
    {
        throw new InvalidOperationException(
            "Completa el tipo de producto antes de realizar correcciones.");
    }

    var origenValido = await db.Bodegas.AnyAsync(
        x => x.Id == input.BodegaOrigenId &&
             x.EmpresaId == empresaId &&
             x.Activo,
        ct);

    var destinoValido = await db.Bodegas.AnyAsync(
        x => x.Id == input.BodegaDestinoId &&
             x.EmpresaId == empresaId &&
             x.Activo,
        ct);

    if (!origenValido || !destinoValido)
    {
        throw new InvalidOperationException(
            "Las bodegas deben estar activas y pertenecer a la empresa.");
    }

    var existenciaOrigen = await db.ExistenciasInventario
        .SingleOrDefaultAsync(
            x => x.EmpresaId == empresaId &&
                 x.ArticuloId == input.ArticuloId &&
                 x.BodegaId == input.BodegaOrigenId,
            ct);

    if (existenciaOrigen is null ||
        existenciaOrigen.Cantidad < input.Cantidad)
    {
        throw new InvalidOperationException(
            "La bodega de origen no tiene existencia suficiente para realizar la corrección.");
    }

    var existenciaDestino = await db.ExistenciasInventario
        .SingleOrDefaultAsync(
            x => x.EmpresaId == empresaId &&
                 x.ArticuloId == input.ArticuloId &&
                 x.BodegaId == input.BodegaDestinoId,
            ct);

    if (existenciaDestino is null)
    {
        existenciaDestino = new ExistenciaInventario
        {
            EmpresaId = empresaId,
            ArticuloId = input.ArticuloId,
            BodegaId = input.BodegaDestinoId,
            Cantidad = 0
        };

        db.ExistenciasInventario.Add(existenciaDestino);
    }

    await ReservasVenta.Validar(db,empresaId,input.BodegaOrigenId,[(input.ArticuloId,input.Cantidad)],ct);
    var saldoOrigenNuevo =
        existenciaOrigen.Cantidad - input.Cantidad;

    var saldoDestinoNuevo =
        existenciaDestino.Cantidad + input.Cantidad;

    if (saldoOrigenNuevo < 0 ||
        saldoDestinoNuevo > Maximo)
    {
        throw new InvalidOperationException(
            "La corrección produciría una existencia fuera del rango permitido.");
    }

    /*
     * Regla especial:
     *
     * Para unidades que NO permiten decimales, la cantidad de la
     * corrección puede ser decimal únicamente si sirve para dejar
     * AMBOS saldos finales en cantidades enteras.
     *
     * Ejemplo permitido:
     *   2.0001 -> 2
     *   4.9999 -> 5
     *
     * Ejemplo rechazado:
     *   5 -> 4.9999
     *   2 -> 2.0001
     */
    if (!unidad.PermiteDecimales)
    {
        var origenEntero =
            decimal.Truncate(saldoOrigenNuevo) == saldoOrigenNuevo;

        var destinoEntero =
            decimal.Truncate(saldoDestinoNuevo) == saldoDestinoNuevo;

        if (!origenEntero || !destinoEntero)
        {
            throw new InvalidOperationException(
                $"La unidad de medida {unidad.Nombre} no permite decimales. La corrección debe dejar existencias enteras en ambas bodegas.");
        }
    }

    existenciaOrigen.Cantidad = saldoOrigenNuevo;
    existenciaDestino.Cantidad = saldoDestinoNuevo;

    if (!await db.ArticulosBodegas.AnyAsync(
            x => x.EmpresaId == empresaId &&
                 x.ArticuloId == input.ArticuloId &&
                 x.BodegaId == input.BodegaDestinoId,
            ct))
    {
        db.ArticulosBodegas.Add(new ArticuloBodega
        {
            EmpresaId = empresaId,
            ArticuloId = input.ArticuloId,
            BodegaId = input.BodegaDestinoId
        });
    }

    var movimiento = new MovimientoInventario
    {
        EmpresaId = empresaId,
        SolicitudId = input.SolicitudId,

        // Sigue siendo físicamente un traslado,
        // pero queda identificado como ajuste.
        Tipo = "Traslado",
        EsAjuste = true,

        ArticuloId = input.ArticuloId,
        BodegaOrigenId = input.BodegaOrigenId,
        BodegaDestinoId = input.BodegaDestinoId,

        Cantidad = input.Cantidad,
        SaldoOrigen = saldoOrigenNuevo,
        SaldoDestino = saldoDestinoNuevo,

        Motivo = motivo,
        Referencia = referencia,

        UsuarioId = usuarioId,
        UsuarioNombre = usuario.NombreUsuario
    };

    await valoracion.AplicarAsync(movimiento, null, ct);
    db.MovimientosInventario.Add(movimiento);

    await db.SaveChangesAsync(ct);
    await tx.CommitAsync(ct);

    return movimiento;
}
}