import { parseValoracion as parseBase } from '../inventario/importesValoracion.ts'
export function parseCompra<T>(text:string):T {
 return parseBase<T>(text.replace(/("(?:\\.|[^"\\])*")(\s*:\s*)(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|"(?:\\.|[^"\\])*"/g,
 (match,key:string|undefined,colon:string,value:string)=>key&&JSON.parse(key)==='total'?`${key}${colon}"${value}"`:match))
}
