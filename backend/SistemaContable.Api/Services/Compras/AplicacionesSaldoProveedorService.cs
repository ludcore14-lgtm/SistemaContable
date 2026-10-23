using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Compras;

public sealed class AplicacionSaldoProveedorRequest
{
    public Guid SolicitudId { get; set; }

    public Guid NotaCreditoId { get; set; }

    public Guid FacturaDestinoId { get; set; }

    public DateOnly Fecha { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public decimal Importe { get; set; }

    public string? HuellaEsperada { get; set; }
}

public sealed class AplicacionesSaldoProveedorService(ApplicationDbContext db)
{
    static DateOnly Hoy =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-6));

    static decimal R(decimal n) =>
        decimal.Round(n, 2, MidpointRounding.AwayFromZero);

    static string Hash(object o) =>
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    JsonSerializer.Serialize(o))));

    
    public async Task<object> Opciones(
        Guid empresa,
        Guid proveedorId,
        string moneda,
        CancellationToken ct)
    {
        moneda = (moneda ?? "").Trim().ToUpperInvariant();

        if (proveedorId == Guid.Empty)
        {
            throw new ArgumentException(
                "Selecciona un proveedor.");
        }

        if (moneda is not ("GTQ" or "USD"))
        {
            throw new ArgumentException(
                "Selecciona una moneda válida.");
        }

        if (!await db.Empresas
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == empresa && x.Activa,
                    ct))
        {
            throw new InvalidOperationException(
                "Empresa inactiva.");
        }

        var proveedor = await db.Proveedores
            .AsNoTracking()
            .Where(x =>
                x.EmpresaId == empresa &&
                x.Id == proveedorId &&
                x.Activo)
            .Select(x => new
            {
                x.Id,
                x.Codigo,
                x.Nombre
            })
            .SingleOrDefaultAsync(ct)
            ?? throw new ArgumentException(
                "Proveedor no encontrado o inactivo.");

        var facturasBase = SaldosCompra.Consultar(db, empresa)
            .Where(f => f.ProveedorId == proveedorId && f.Moneda == moneda)
            .Select(f => new { f.Id, f.Referencia, f.Vencimiento,
                FechaContable = db.FacturasCompra.Where(x => x.Id == f.Id).Select(x => x.FechaContable).Single(), saldoPendiente = f.Pendiente });

        var facturas = await facturasBase
            .Where(x => x.saldoPendiente > 0)
            .OrderBy(x => x.Vencimiento)
            .ThenBy(x => x.Referencia)
            .Select(x => new
            {
                id = x.Id,
                referencia = x.Referencia,
                fechaContable = x.FechaContable,
                vencimiento = x.Vencimiento,
                saldoPendiente = x.saldoPendiente
            })
            .Take(200)
            .ToListAsync(ct);

        var creditosConsulta =
            from nota in db.NotasCreditoCompra.AsNoTracking()

            join factura in db.FacturasCompra.AsNoTracking()
                on nota.FacturaId equals factura.Id

            join saldo in SaldosCompra.Consultar(db, empresa)
                on factura.Id equals saldo.Id

            where
                nota.EmpresaId == empresa &&
                nota.ProveedorId == proveedorId &&
                factura.EmpresaId == empresa &&
                factura.ProveedorId == proveedorId &&
                factura.Moneda == moneda

            let aplicadoDesdeNota =
                db.AplicacionesSaldoProveedor
                    .Where(a =>
                        a.EmpresaId == empresa &&
                        a.NotaCreditoId == nota.Id)
                    .Sum(a => (decimal?)a.Importe) ?? 0

            let saldoFactura = saldo.Pendiente

            let saldoFavorFactura =
                saldoFactura < 0
                    ? -saldoFactura
                    : 0

            let saldoNota =
                nota.Total - aplicadoDesdeNota

            let saldoDisponible =
                saldoFavorFactura < saldoNota
                    ? saldoFavorFactura
                    : saldoNota

            where saldoDisponible > 0

            orderby nota.Fecha, nota.Id

            select new
            {
                notaCreditoId = nota.Id,

                notaCredito =
                    nota.Serie + "-" + nota.Numero,

                facturaOrigenId = factura.Id,
                facturaOrigen = factura.Referencia,

                fecha = nota.Fecha,

                saldoDisponible
            };

        var creditos = await creditosConsulta
            .Take(200)
            .ToListAsync(ct);

        return new
        {
            fecha = Hoy,

            proveedor,

            moneda,

            totalCreditos = creditos.Count,
            creditos,

            totalFacturas = facturas.Count,
            facturas
        };
    }
    
    public async Task<object> Procesar(
        Guid empresa,
        Guid usuario,
        AplicacionSaldoProveedorRequest p,
        bool confirmar,
        CancellationToken ct)
    {
        if (p.SolicitudId == Guid.Empty ||
            p.NotaCreditoId == Guid.Empty ||
            p.FacturaDestinoId == Guid.Empty ||
            p.Fecha == default ||
            p.Fecha > Hoy)
        {
            throw new ArgumentException(
                "Indica nota de crédito, factura destino y fecha no futura.");
        }

        if (p.Importe <= 0 ||
            p.Importe > 9999999999999999.99m ||
            R(p.Importe) != p.Importe)
        {
            throw new ArgumentException(
                "El importe debe ser positivo y tener hasta dos decimales.");
        }

        var hash = Hash(new
        {
            empresa,
            usuario,
            p.SolicitudId,
            p.NotaCreditoId,
            p.FacturaDestinoId,
            p.Fecha,
            p.Importe
        });

        await using var tx =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        var recurso = "inventario-movimientos-" + empresa;

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            DECLARE @r int;
            EXEC @r = sys.sp_getapplock
                @Resource = {recurso},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 10000;
            IF @r < 0
                THROW 51000, 'Cuentas por pagar ocupadas', 1;
            """,
            ct);

        var anterior =
            await db.AplicacionesSaldoProveedor
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.EmpresaId == empresa &&
                         x.SolicitudId == p.SolicitudId,
                    ct);

        if (anterior != null)
        {
            if (anterior.HuellaSolicitud != hash)
            {
                throw new InvalidOperationException(
                    "La solicitud ya se utilizó con otros datos.");
            }

            await tx.CommitAsync(ct);

            return new
            {
                registrado = true,
                aplicacion = anterior
            };
        }

        if (!await db.Empresas.AnyAsync(
                x => x.Id == empresa && x.Activa,
                ct))
        {
            throw new InvalidOperationException(
                "Empresa inactiva.");
        }

        var nota =
            await db.NotasCreditoCompra
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.EmpresaId == empresa &&
                         x.Id == p.NotaCreditoId,
                    ct)
            ?? throw new ArgumentException(
                "Nota de crédito no encontrada en esta empresa.");

        var origen =
            await db.FacturasCompra
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.EmpresaId == empresa &&
                         x.Id == nota.FacturaId,
                    ct)
            ?? throw new InvalidOperationException(
                "La factura origen de la nota de crédito no existe.");

        var destino =
            await db.FacturasCompra
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.EmpresaId == empresa &&
                         x.Id == p.FacturaDestinoId,
                    ct)
            ?? throw new ArgumentException(
                "Factura destino no encontrada en esta empresa.");

        if (origen.Id == destino.Id)
        {
            throw new ArgumentException(
                "La factura origen y la factura destino deben ser diferentes.");
        }

        if (nota.ProveedorId != origen.ProveedorId ||
            destino.ProveedorId != origen.ProveedorId)
        {
            throw new ArgumentException(
                "La nota de crédito y ambas facturas deben pertenecer al mismo proveedor.");
        }

        if (!string.Equals(
                origen.Moneda,
                destino.Moneda,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "La factura origen y la factura destino deben tener la misma moneda.");
        }

        if (p.Fecha < nota.Fecha ||
            p.Fecha < destino.FechaContable)
        {
            throw new ArgumentException(
                "La fecha de aplicación no puede ser anterior a la nota de crédito ni a la factura destino.");
        }

        var saldoOrigen = (await SaldosCompra.Consultar(db, empresa).SingleAsync(x => x.Id == origen.Id, ct)).Pendiente;

        
        var saldoFavorFactura =
            saldoOrigen < 0 ? -saldoOrigen : 0;

        var aplicadoDesdeNota =
            await db.AplicacionesSaldoProveedor
                .AsNoTracking()
                .Where(x =>
                    x.EmpresaId == empresa &&
                    x.NotaCreditoId == nota.Id)
                .SumAsync(x => (decimal?)x.Importe, ct) ?? 0;

        var saldoDisponibleNota =
            nota.Total - aplicadoDesdeNota;

        var saldoFavorDisponible =
            Math.Min(
                saldoFavorFactura,
                saldoDisponibleNota);

        if (saldoFavorDisponible <= 0)
        {
            throw new InvalidOperationException(
                "La nota de crédito seleccionada ya no tiene saldo a favor disponible.");
        } 
        
         

        var saldoDestino = (await SaldosCompra.Consultar(db, empresa).SingleAsync(x => x.Id == destino.Id, ct)).Pendiente;

        if (saldoDestino <= 0)
        {
            throw new InvalidOperationException(
                "La factura destino no tiene saldo pendiente.");
        }

        if (p.Importe > saldoFavorDisponible)
        {
            throw new InvalidOperationException(
                "El importe supera el saldo a favor disponible.");
        }

        if (p.Importe > saldoDestino)
        {
            throw new InvalidOperationException(
                "El importe supera el saldo pendiente de la factura destino.");
        }

        await SaldosCompra.ValidarFecha(db, empresa, origen.Id, p.Fecha, ct);
        await SaldosCompra.ValidarFecha(db, empresa, destino.Id, p.Fecha, ct);
        // Un traslado no guarda base contable GTQ. Evitar que invalide anticipos USD ya aplicados.
        if (origen.Moneda == "USD" && await SaldosCompra.AplicacionesVigentes(db, empresa).AnyAsync(a => a.FacturaId == origen.Id || a.FacturaId == destino.Id, ct))
            throw new InvalidOperationException("No se puede trasladar saldo USD de facturas con anticipos aplicados sin valoración GTQ del traslado.");
        var revision = Hash(new
        {
            hash,
            saldoOrigen,
            saldoFavorFactura,
            aplicadoDesdeNota,
            saldoDisponibleNota,
            saldoFavorDisponible,
            saldoDestino,
            moneda = origen.Moneda,
            proveedorId = origen.ProveedorId
        });

        if (!confirmar)
        {
            await tx.CommitAsync(ct);

            return new
            {
                registrado = false,
                huella = revision,

                notaCredito = nota.Serie + "-" + nota.Numero,

                facturaOrigen = origen.Referencia,
                facturaDestino = destino.Referencia,

                proveedor = origen.ProveedorNombre,
                moneda = origen.Moneda,

                importe = p.Importe,

                saldoFavorDisponible,
                saldoFavorPosterior =
                    saldoFavorDisponible - p.Importe,

                saldoDestino,
                saldoDestinoPosterior =
                    saldoDestino - p.Importe
            };
        }

        if (p.HuellaEsperada != revision)
        {
            throw new InvalidOperationException(
                "Los saldos o los datos cambiaron. Revisa nuevamente la aplicación.");
        }

        var actor =
            await db.Usuarios
                .Where(x => x.Id == usuario && x.Activo)
                .Select(x => x.NombreUsuario)
                .SingleAsync(ct);

        var aplicacion = new AplicacionSaldoProveedor
        {
            EmpresaId = empresa,
            ProveedorId = origen.ProveedorId,

            NotaCreditoId = nota.Id,

            FacturaOrigenId = origen.Id,
            FacturaDestinoId = destino.Id,

            SolicitudId = p.SolicitudId,

            Fecha = p.Fecha,

            // Nunca confiamos en una moneda enviada por el frontend.
            Moneda = origen.Moneda,

            Importe = p.Importe,

            Usuario = actor,
            HuellaSolicitud = hash
        };

        db.AplicacionesSaldoProveedor.Add(aplicacion);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new
        {
            registrado = true,
            aplicacion,

            notaCredito = nota.Serie + "-" + nota.Numero,
            facturaOrigen = origen.Referencia,
            facturaDestino = destino.Referencia,

            saldoFavorPosterior =
                saldoFavorDisponible - p.Importe,

            saldoDestinoPosterior =
                saldoDestino - p.Importe
        };
    }
}