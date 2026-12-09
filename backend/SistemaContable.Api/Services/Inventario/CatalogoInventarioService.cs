using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SistemaContable.Api.Data;
using SistemaContable.Api.DTOs.Inventario;
using SistemaContable.Api.Models.Entities;

namespace SistemaContable.Api.Services.Inventario;

public sealed class CatalogoInventarioService(ApplicationDbContext db)
{
    private static decimal? Precio(string? valor) {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        if (!System.Text.RegularExpressions.Regex.IsMatch(valor, @"^\d{1,10}(\.\d{1,2})?$") || !decimal.TryParse(valor, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var precio) || precio > 9999999999.99m) throw new ArgumentException("El precio debe ser positivo o cero, con hasta dos decimales y sin separadores de miles.");
        return precio;
    }
    private static string Imagen(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "";
        const int maxCaracteres = 1_500_000;
        if (valor.Length > maxCaracteres || !System.Text.RegularExpressions.Regex.IsMatch(valor, @"^data:image/(jpeg|png|webp);base64,[A-Za-z0-9+/]+={0,2}$"))
            throw new ArgumentException("La imagen debe ser JPG, PNG o WebP y no superar aproximadamente 1 MB.");
        return valor;
    }
    public static bool TipoValido(string tipo) => tipo is "unidades" or "bodegas" or "productos";
    public static bool TipoProductoValido(string? tipo) => tipo is "ActivoFijo" or "Venta" or "Produccion" or "Servicio";

    private async Task ValidarAsignacionAsync(Guid empresaId, Guid? bodegaId, string? tipoProducto, CancellationToken ct)
    {
        if (!TipoProductoValido(tipoProducto)) throw new ArgumentException("Selecciona el tipo de producto: activo fijo, para venta o para producción.");
        if(tipoProducto=="Servicio"){if(bodegaId!=null)throw new ArgumentException("Un servicio no tiene bodega ni existencias.");return;}
        if (bodegaId is null || bodegaId == Guid.Empty) throw new ArgumentException("Selecciona una bodega predeterminada.");
        if (!await db.Bodegas.AnyAsync(x => x.Id == bodegaId && x.EmpresaId == empresaId && x.Activo, ct))
            throw new InvalidOperationException("La bodega debe estar activa y pertenecer a esta empresa.");
    }

    private async Task EmpresaAsync(Guid empresaId, bool escritura, CancellationToken ct)
    {
        var empresa = await db.Empresas.SingleOrDefaultAsync(e => e.Id == empresaId, ct)
            ?? throw new KeyNotFoundException("La empresa no existe.");
        if (escritura && !empresa.Activa) throw new InvalidOperationException("La empresa está inactiva. Solo se permite consultar sus catálogos.");
    }

    public Task<List<CatalogoInventarioResponse>> ListarAsync(Guid empresaId, string tipo, CancellationToken ct) => tipo switch
    {
        "productos" => ListarAsync<Articulo>(empresaId, tipo, ct),
        "bodegas" => ListarAsync<Bodega>(empresaId, tipo, ct),
        "unidades" => ListarAsync<UnidadMedida>(empresaId, tipo, ct),
        _ => throw new KeyNotFoundException("El catálogo no existe.")
    };

    public Task<CatalogoInventarioResponse> GuardarAsync(Guid empresaId, string tipo, Guid? id, CatalogoInventarioRequest input, CancellationToken ct) => tipo switch
    {
        "productos" => GuardarAsync<Articulo>(empresaId, tipo, id, input, ct),
        "bodegas" => GuardarAsync<Bodega>(empresaId, tipo, id, input, ct),
        "unidades" => GuardarAsync<UnidadMedida>(empresaId, tipo, id, input, ct),
        _ => throw new KeyNotFoundException("El catálogo no existe.")
    };

    public Task<CatalogoInventarioResponse> EstadoAsync(Guid empresaId, string tipo, Guid id, bool activo, CancellationToken ct) => tipo switch
    {
        "productos" => EstadoAsync<Articulo>(empresaId, tipo, id, activo, ct),
        "bodegas" => EstadoAsync<Bodega>(empresaId, tipo, id, activo, ct),
        "unidades" => EstadoAsync<UnidadMedida>(empresaId, tipo, id, activo, ct),
        _ => throw new KeyNotFoundException("El catálogo no existe.")
    };

    private async Task<List<CatalogoInventarioResponse>> ListarAsync<T>(Guid empresaId, string tipo, CancellationToken ct) where T : RegistroInventario, new()
    {
        await EmpresaAsync(empresaId, false, ct);
        var rows = await db.Set<T>().AsNoTracking()
            .Where(x => x.EmpresaId == empresaId).OrderBy(x => x.Codigo).ToListAsync(ct);
        return rows.Select(x => Mapear(x, tipo)).ToList();
    }

    private async Task<CatalogoInventarioResponse> GuardarAsync<T>(Guid empresaId, string tipo, Guid? id, CatalogoInventarioRequest input, CancellationToken ct) where T : RegistroInventario, new()
    {
        if (tipo != "productos" && (input.PrecioVentaGTQ is not null || input.PrecioVentaUSD is not null)) throw new ArgumentException("Los precios corresponden únicamente a artículos.");
        // Serializa validación y cambio para que desactivar una unidad no compita con asignarla.
        await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        if(tx!=null)await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int;EXEC @r=sys.sp_getapplock @Resource={"inventario-movimientos-"+empresaId},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;IF @r<0 THROW 51000,'Inventario ocupado',1;",ct);
        await EmpresaAsync(empresaId, true, ct);
        TipoArticulo? clasificacion=null;
        if(tipo=="productos"){clasificacion=await new TiposArticuloService(db).Resolver(empresaId,input.TipoArticuloId,input.TipoProducto,ct);input.TipoProducto=clasificacion.Comportamiento;if(!id.HasValue&&string.IsNullOrWhiteSpace(input.Codigo))input.Codigo=await new TiposArticuloService(db).Siguiente(empresaId,clasificacion,ct);}
        var nombre = input.Nombre.Trim();
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre es obligatorio.");
        var codigo = input.Codigo.Trim().ToUpperInvariant();
        if (tipo == "bodegas" && !id.HasValue)
        {
            var slug = System.Text.RegularExpressions.Regex.Replace(nombre.Normalize(System.Text.NormalizationForm.FormD), @"[\u0300-\u036f]", "");
            slug = System.Text.RegularExpressions.Regex.Replace(slug.ToUpperInvariant(), @"[^A-Z0-9]+", "-").Trim('-');
            var prefijo = "BDG-" + (slug.Length == 0 ? "BODEGA" : slug[..Math.Min(slug.Length, 25)]);
            codigo = prefijo;
            var consecutivo = 2;
            while (await db.Bodegas.AnyAsync(x => x.EmpresaId == empresaId && x.Codigo == codigo, ct))
            {
                var sufijo = "-" + consecutivo++;
                codigo = prefijo[..Math.Min(prefijo.Length, 30 - sufijo.Length)] + sufijo;
            }
        }
        else if (string.IsNullOrWhiteSpace(codigo)) throw new ArgumentException("El código de unidad o bodega es obligatorio.");
        T row;
        if (id.HasValue)
            row = await db.Set<T>().SingleOrDefaultAsync(x => x.Id == id && x.EmpresaId == empresaId, ct)
                ?? throw new KeyNotFoundException("El registro no existe en este catálogo de la empresa.");
        else
            row = new T { EmpresaId = empresaId, Codigo = codigo, Nombre = nombre };

        if (await db.Set<T>().AnyAsync(x => x.EmpresaId == empresaId && x.Codigo == codigo && x.Id != row.Id, ct))
            throw new InvalidOperationException("Ya existe un registro con ese código en este catálogo, incluso si está inactivo.");

        if (row is Articulo articulo)
        {
            if (input.PermiteDecimales is not null)
                throw new ArgumentException("Solo las unidades de medida pueden definir si permiten decimales.");

            if (input.UnidadMedidaId is null || input.UnidadMedidaId == Guid.Empty)
                throw new ArgumentException("Selecciona una unidad de medida.");

            var unidad = await db.UnidadesMedida.SingleOrDefaultAsync(
                x => x.Id == input.UnidadMedidaId && x.EmpresaId == empresaId, ct);

            if (unidad is null || !unidad.Activo)
                throw new InvalidOperationException("La unidad debe estar activa y pertenecer a esta empresa.");

    // Evita cambiar el significado de las cantidades históricas cuando se agreguen movimientos.
            if (id.HasValue && articulo.UnidadMedidaId != input.UnidadMedidaId)
                throw new InvalidOperationException(
                    "La unidad base de un producto no puede cambiarse. Crea otro producto para una unidad distinta.");

            await ValidarAsignacionAsync(
                empresaId,
                input.BodegaPredeterminadaId,
                input.TipoProducto,
                ct);

            if(id.HasValue&&articulo.TipoProducto!=input.TipoProducto&&(await db.ActivosFijos.AnyAsync(x=>x.ArticuloId==articulo.Id,ct)||await db.MovimientosInventario.AnyAsync(x=>x.ArticuloId==articulo.Id,ct)||await db.DocumentosVenta.AnyAsync(x=>x.DatosJson.Contains(articulo.Id.ToString()),ct)||await db.PreparacionesFacturaVenta.AnyAsync(x=>x.DatosJson.Contains(articulo.Id.ToString()),ct)))throw new InvalidOperationException("El artículo tiene operaciones históricas; conserva su comportamiento.");
            articulo.TipoArticuloId=clasificacion!.Id;
            articulo.UnidadMedidaId = input.UnidadMedidaId.Value;
            articulo.BodegaPredeterminadaId = input.BodegaPredeterminadaId;
            articulo.TipoProducto = input.TipoProducto;
            articulo.PrecioVentaGTQ = input.TipoProducto is "Venta" or "Servicio" ? Precio(input.PrecioVentaGTQ) : null;
            articulo.PrecioVentaUSD = input.TipoProducto is "Venta" or "Servicio" ? Precio(input.PrecioVentaUSD) : null;
            articulo.TiendaVisible = articulo.TipoProducto == "Venta" && input.TiendaVisible;

            if (input.TipoProducto!="Servicio" && !await db.ArticulosBodegas.AnyAsync(
                    x => x.EmpresaId == empresaId &&
                        x.ArticuloId == row.Id &&
                        x.BodegaId == input.BodegaPredeterminadaId, ct))
            {
                db.ArticulosBodegas.Add(new ArticuloBodega
                {
                    EmpresaId = empresaId,
                    ArticuloId = row.Id,
                    BodegaId = input.BodegaPredeterminadaId!.Value
                });
            }
        }
        else if (row is UnidadMedida unidad)
        {
            if (input.UnidadMedidaId is not null ||
                input.BodegaPredeterminadaId is not null ||
                input.TipoProducto is not null)
            {
                throw new ArgumentException(
                    "Las unidades de medida no pueden tener unidad, bodega predeterminada o tipo de producto.");
            }

            unidad.PermiteDecimales = input.PermiteDecimales ?? false;
        }
        else
        {
            if (input.UnidadMedidaId is not null ||
                input.BodegaPredeterminadaId is not null ||
                input.TipoProducto is not null ||
                input.PermiteDecimales is not null)
            {
                throw new ArgumentException(
                    "Estos datos no corresponden a este tipo de catálogo.");
            }
        }

        row.Codigo = codigo; row.Nombre = nombre;
        if (row is Articulo articuloImagen) articuloImagen.ImagenDataUrl = Imagen(input.ImagenDataUrl);
        if (!id.HasValue) db.Set<T>().Add(row);
        await PersistirAsync(ct);
        if(tx!=null) await tx.CommitAsync(ct);
        return Mapear(row, tipo);
    }

    private async Task<CatalogoInventarioResponse> EstadoAsync<T>(Guid empresaId, string tipo, Guid id, bool activo, CancellationToken ct) where T : RegistroInventario, new()
    {
        await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        await EmpresaAsync(empresaId, true, ct);
        var row = await db.Set<T>().SingleOrDefaultAsync(x => x.Id == id && x.EmpresaId == empresaId, ct)
            ?? throw new KeyNotFoundException("El registro no existe en este catálogo de la empresa.");
        if (tipo == "unidades" && !activo && await db.Articulos.AnyAsync(x => x.EmpresaId == empresaId && x.UnidadMedidaId == id, ct))
            throw new InvalidOperationException("La unidad está asignada a productos y no puede desactivarse.");
        if (tipo == "bodegas" && !activo && await db.Articulos.AnyAsync(x => x.EmpresaId == empresaId && x.BodegaPredeterminadaId == id, ct))
            throw new InvalidOperationException("La bodega está asignada a productos. Cambia primero su bodega predeterminada.");
        if (!activo && tipo == "bodegas" && await db.ExistenciasInventario.AnyAsync(x => x.EmpresaId == empresaId && x.BodegaId == id && x.Cantidad > 0, ct))
            throw new InvalidOperationException("La bodega tiene existencias. Trasládalas o registra su salida antes de desactivarla.");
        if (!activo && tipo == "productos" && await db.ExistenciasInventario.AnyAsync(x => x.EmpresaId == empresaId && x.ArticuloId == id && x.Cantidad > 0, ct))
            throw new InvalidOperationException("El artículo tiene existencias y no puede desactivarse.");
        if (row is Articulo articulo && activo)
        {
            await ValidarAsignacionAsync(empresaId, articulo.BodegaPredeterminadaId, articulo.TipoProducto, ct);
            if (!await db.UnidadesMedida.AnyAsync(x => x.Id == articulo.UnidadMedidaId && x.EmpresaId == empresaId && x.Activo, ct))
                throw new InvalidOperationException("Activa primero la unidad de medida del artículo.");
        }
        if (row.Activo != activo) { row.Activo = activo; await PersistirAsync(ct); }
        if(tx!=null) await tx.CommitAsync(ct);
        return Mapear(row, tipo);
    }

    private async Task PersistirAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new InvalidOperationException("Ya existe un registro con ese código en este catálogo."); }
    }

    private static CatalogoInventarioResponse Mapear(RegistroInventario x, string tipo) => new(
        x.Id,
        x.EmpresaId,
        tipo,
        x.Codigo,
        x.Nombre,
        x.Activo,
        (x as Articulo)?.UnidadMedidaId,
        (x as Articulo)?.BodegaPredeterminadaId,
        (x as Articulo)?.TipoProducto,
        (x as UnidadMedida)?.PermiteDecimales,
        x.CreatedAtUtc,
        x.UpdatedAtUtc,
        (x as Articulo)?.PrecioVentaGTQ?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
        (x as Articulo)?.PrecioVentaUSD?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),(x as Articulo)?.TipoArticuloId,(x as Articulo)?.ImagenDataUrl,(x as Articulo)?.TiendaVisible ?? false);
}
