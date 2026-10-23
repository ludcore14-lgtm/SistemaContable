import test from 'node:test'
import assert from 'node:assert/strict'
import { estadosFinancieros } from './estados.ts'
const filtro={empresaId:'e',desde:'2026-10-01',hasta:'2026-10-02'}
const cuentas=['Activo','Pasivo','Patrimonio','Ingreso','Costo','Gasto'].map((tipo,i)=>({id:tipo,empresaId:'e',tipo,codigo:String(i),nombre:tipo}))
const a=(fecha,detalles)=>({empresaId:'e',fecha,anulado:false,detalles:detalles.map(([cuentaContableId,debe,haber])=>({cuentaContableId,debe,haber}))})
test('Balance incorpora resultado acumulado y ER solo movimientos del rango',()=>{
 const rows=[a('2026-09-01',[['Activo','100','0'],['Patrimonio','0','100']]),a('2026-09-30',[['Activo','50','0'],['Ingreso','0','50']]),a('2026-10-01',[['Activo','100','0'],['Ingreso','0','100']]),a('2026-10-02',[['Gasto','30','0'],['Activo','0','30']])]
 const e=estadosFinancieros(rows,cuentas,filtro)
 assert.equal(e.activo,22000n);assert.equal(e.resultadoPeriodo,7000n);assert.equal(e.resultadoAcumulado,12000n);assert.equal(e.diferencia,0n)
})
test('No oculta saldos negativos ni cuentas sin clasificación',()=>{
 const rows=[a('2026-10-01',[['Activo','0','10'],['Pasivo','10','0']])]
 const e=estadosFinancieros(rows,cuentas,filtro);assert.equal(e.activo,-1000n);assert.equal(e.pasivo,-1000n);assert.equal(e.diferencia,0n)
 assert.throws(()=>estadosFinancieros(rows,[],filtro),/clasificación/)
})
