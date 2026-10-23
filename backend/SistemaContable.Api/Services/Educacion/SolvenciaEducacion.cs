using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Educacion;
public sealed record SolvenciaResultado(string Estado,DateOnly Fecha,decimal Vencido,decimal Mora,decimal PorVencer,decimal Total);
public static class SolvenciaEducacion {
    public static SolvenciaResultado Calcular(IEnumerable<EduCargo> cargos,IEnumerable<EduPago> pagos,DateOnly fecha){
        decimal vencido=0,mora=0,porVencer=0;
        foreach(var c in cargos.Where(x=>!x.Anulado)){
            var s=SaldoEducacion.Calcular(c,pagos,fecha);mora+=s.Mora;
            if(fecha>(c.Vencimiento??c.Mes.AddDays(15)))vencido+=s.Mensualidad;else porVencer+=s.Mensualidad;
        }
        return new(vencido>0?"Insolvente":mora>0?"Mora pendiente":"Solvente",fecha,vencido,mora,porVencer,vencido+mora+porVencer);
    }
}
