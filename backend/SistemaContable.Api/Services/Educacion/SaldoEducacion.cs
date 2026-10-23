using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Educacion;

public sealed record SaldoColegiatura(decimal Mensualidad, decimal Mora, decimal MoraGenerada, decimal MensualidadPagada, decimal MoraPagada);
public static class SaldoEducacion
{
    public static DateOnly Hoy => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-6)).DateTime);
    // Cada cargo genera mora únicamente durante su propio mes. La deuda anterior
    // conserva esa mora: no se multiplica por las mensualidades acumuladas.
    public static SaldoColegiatura Calcular(EduCargo cargo, IEnumerable<EduPago> historial, DateOnly fecha)
    {
        if (cargo.Anulado) return new(0, 0, 0, 0, 0);
        var pagos = historial.Where(p => p.CargoId == cargo.Id && p.EmpresaId == cargo.EmpresaId && !p.Anulado && p.Fecha <= fecha).OrderBy(p => p.Fecha).ThenBy(p => p.CreatedAtUtc).ToList();
        decimal principal = 0, moraPagada = 0;
        var hasta = fecha;
        foreach (var pago in pagos)
        {
            principal += pago.Mensualidad;
            moraPagada += pago.Mora;
            if (principal >= cargo.Mensualidad) { hasta = pago.Fecha; break; }
        }
        // Después de liquidar el principal se puede seguir abonando la mora.
        moraPagada = pagos.Sum(p => p.Mora);
        principal = pagos.Sum(p => p.Mensualidad);
        var inicio = new DateOnly(cargo.Mes.Year, cargo.Mes.Month, 17);
        var fin = new DateOnly(cargo.Mes.Year, cargo.Mes.Month, DateTime.DaysInMonth(cargo.Mes.Year, cargo.Mes.Month));
        if (hasta > fin) hasta = fin;
        var dias = Math.Max(0, hasta.DayNumber - inicio.DayNumber + 1);
        var generada = cargo.Concepto == "Mensualidad" ? Math.Min(225m, dias * 15m) : 0m;
        return new(Math.Max(0, cargo.Mensualidad - principal), Math.Max(0, generada - moraPagada), generada, principal, moraPagada);
    }
}
