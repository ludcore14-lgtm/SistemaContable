export function esTipoCuenta(tipo: number|string, esperado: 'Activo'|'Pasivo'|'Ingreso'):boolean {
 const numeros={Activo:0,Pasivo:1,Ingreso:3}
 return tipo===esperado||tipo===numeros[esperado]
}
