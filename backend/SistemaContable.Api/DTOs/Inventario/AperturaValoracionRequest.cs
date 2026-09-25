namespace SistemaContable.Api.DTOs.Inventario;
public sealed record CostoInventarioInput(decimal CostoUnitario, string Moneda = "GTQ", decimal TipoCambio = 1m)
{
    public decimal EnQuetzales()
    {
        if (Moneda is not ("GTQ" or "USD") || CostoUnitario < 0 || CostoUnitario > 999999999.999999m || decimal.Round(CostoUnitario, 6) != CostoUnitario)
            throw new ArgumentException("Indica un costo no negativo de hasta seis decimales en GTQ o USD.");
        if (TipoCambio <= 0 || TipoCambio > 9999.999999m || decimal.Round(TipoCambio, 6) != TipoCambio || (Moneda == "GTQ" && TipoCambio != 1))
            throw new ArgumentException("El tipo de cambio debe ser GTQ por 1 USD, positivo y con hasta seis decimales. En GTQ debe ser 1.");
        var valor = decimal.Round(CostoUnitario * TipoCambio, 6, MidpointRounding.AwayFromZero);
        if (valor > 999999999.999999m) throw new ArgumentException("El costo convertido excede el máximo permitido.");
        return valor;
    }
}
public sealed class AperturaValoracionRequest
{
    public Guid SolicitudId { get; set; }
    public Guid ArticuloId { get; set; }
    public decimal CantidadEsperada { get; set; }
    public CostoInventarioInput? Costo { get; set; }
    public string Motivo { get; set; } = "";
    public string Referencia { get; set; } = "";
}
