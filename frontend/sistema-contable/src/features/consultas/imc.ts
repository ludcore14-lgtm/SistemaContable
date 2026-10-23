// Adult reference: https://www.cdc.gov/bmi/adult-calculator/bmi-categories.html
export const rangosImc=[
 {nombre:'Bajo peso',rango:'Menor de 18.5',limite:18.5},
 {nombre:'Peso saludable',rango:'18.5 a menos de 25',limite:25},
 {nombre:'Sobrepeso',rango:'25 a menos de 30',limite:30},
 {nombre:'Obesidad clase I',rango:'30 a menos de 35',limite:35},
 {nombre:'Obesidad clase II',rango:'35 a menos de 40',limite:40},
 {nombre:'Obesidad clase III',rango:'40 o más',limite:Infinity},
]
export function rangoImc(valor:number){return Number.isFinite(valor)&&valor>0?rangosImc.find(r=>valor<r.limite)??null:null}
export function edadEnFecha(nacimiento:string|null|undefined,fecha:string){
 if(!nacimiento||!/^\d{4}-\d{2}-\d{2}$/.test(nacimiento)||!/^\d{4}-\d{2}-\d{2}$/.test(fecha)||nacimiento>fecha)return null
 const [a,m,d]=nacimiento.split('-').map(Number),[aa,mm,dd]=fecha.split('-').map(Number)
 return aa-a-(mm<m||(mm===m&&dd<d)?1:0)
}
