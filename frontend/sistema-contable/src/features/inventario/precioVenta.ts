export function convertirPrecioUSD(precio: string, tasa: string): string {
 if (!/^\d{1,10}(\.\d{1,2})?$/.test(precio) || !/^\d{1,4}(\.\d{1,6})?$/.test(tasa)) return ''
 const fijo = (v: string, d: number) => {const [n,f='']=v.split('.');return BigInt(n)*10n**BigInt(d)+BigInt(f.padEnd(d,'0'))}
 const t=fijo(tasa,6);if(t===0n)return ''
 const centavos=(fijo(precio,2)*1000000n+t/2n)/t
 if(centavos>999999999999n)return ''
 return `${centavos/100n}.${String(centavos%100n).padStart(2,'0')}`
}
