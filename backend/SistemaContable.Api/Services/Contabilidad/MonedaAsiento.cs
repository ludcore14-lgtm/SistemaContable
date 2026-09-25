using SistemaContable.Api.DTOs.Contabilidad;
namespace SistemaContable.Api.Services.Contabilidad;

public static class MonedaAsiento
{
    public static List<DetalleAsientoCrearDto> Convertir(string? moneda, decimal tasa, DateOnly fecha, DateOnly? fechaTasa, string? fuente, IReadOnlyList<DetalleAsientoCrearDto> detalles)
    {
        if (moneda is not ("GTQ" or "USD")) throw new ArgumentException("Selecciona GTQ o USD.");
        if (tasa <= 0 || tasa > 9999.999999m || decimal.Round(tasa,6) != tasa || moneda == "GTQ" && tasa != 1)
            throw new ArgumentException("Indica una tasa positiva de hasta seis decimales, expresada en GTQ por USD. En GTQ debe ser 1.");
        if (moneda == "USD" && (fechaTasa != fecha || string.IsNullOrWhiteSpace(fuente) || fuente.Trim().Length > 100))
            throw new ArgumentException("Indica la fuente y la fecha del tipo de cambio correspondiente a la fecha del asiento.");
        var resultado = detalles.Select(d => new DetalleAsientoCrearDto {
            CuentaContableId = d.CuentaContableId, Descripcion = d.Descripcion,
            Debe = decimal.Round(d.Debe * tasa,2,MidpointRounding.AwayFromZero),
            Haber = decimal.Round(d.Haber * tasa,2,MidpointRounding.AwayFromZero)
        }).ToList();
        if (resultado.Any(d => d.Debe > 9999999999999999.99m || d.Haber > 9999999999999999.99m))
            throw new ArgumentException("La conversión a GTQ supera el importe máximo permitido.");
        if (resultado.Any(d => d.Debe == 0 && d.Haber == 0))
            throw new ArgumentException("Una línea se convierte en cero quetzales. Revisa su importe o agrupa las líneas del mismo concepto y cuenta.");
        if (resultado.Sum(d => d.Debe) != resultado.Sum(d => d.Haber))
            throw new InvalidOperationException("La conversión por línea deja una diferencia de redondeo en GTQ. Agrupa líneas de la misma cuenta o registra un asiento GTQ documentado con la diferencia explícita; no se alteraron los importes originales.");
        return resultado;
    }
}
