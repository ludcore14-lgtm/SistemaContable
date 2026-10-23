import test from 'node:test'
import assert from 'node:assert/strict'
import ExcelJS from 'exceljs'
import { leerExcel } from './leerExcel.ts'
import { validarFila } from './importacion.ts'
import { crearPlantillaExcel } from './plantillaExcel.ts'
test('Plantilla Excel conserva encabezados y acepta movimientos al completarla', async () => {
  const buffer = await crearPlantillaExcel()
  const wb = new ExcelJS.Workbook(); await wb.xlsx.load(buffer)
  const hoja = wb.getWorksheet('Extracto')
  assert.deepEqual(hoja.getRow(1).values.slice(1), ['fecha','referencia','concepto','importe'])
  assert.equal(hoja.rowCount, 1)
  assert.equal(hoja.getColumn(2).numFmt, '@')
  hoja.addRow([new Date('2026-10-02T00:00:00Z'),'000123','Pago',-56])
  const hojas = await leerExcel(await wb.xlsx.writeBuffer())
  const fila = validarFila(hojas[0].filas[1], [0,1,2,3], '2026-10-02','2026-10-02')
  assert.equal(fila.referencia, '000123'); assert.equal(fila.importe, '-56.00')
})
test('Lee XLSX con fecha Excel, importe negativo y varias hojas', async () => {
  const wb = new ExcelJS.Workbook(), hoja = wb.addWorksheet('Extracto')
  hoja.addRow(['Fecha','Referencia','Concepto','Importe'])
  hoja.addRow([new Date('2026-10-02T00:00:00Z'),'00123','Pago',-56])
  wb.addWorksheet('Otra').addRow(['Notas'])
  const buffer = await wb.xlsx.writeBuffer()
  const hojas = await leerExcel(buffer)
  assert.equal(hojas.length, 2)
  const fila = validarFila(hojas[0].filas[1], [0,1,2,3], '2026-10-02','2026-10-02')
  assert.equal(fila.fecha,'2026-10-02'); assert.equal(fila.importe,'-56.00'); assert.equal(fila.referencia,'00123')
})
test('Rechaza fórmulas y archivos corruptos', async () => {
  const wb = new ExcelJS.Workbook(); wb.addWorksheet('Extracto').addRow([{ formula:'1+2',result:3 }])
  const buffer = await wb.xlsx.writeBuffer()
  await assert.rejects(() => leerExcel(buffer), /fórmulas/)
  await assert.rejects(() => leerExcel(new ArrayBuffer(2)))
})
