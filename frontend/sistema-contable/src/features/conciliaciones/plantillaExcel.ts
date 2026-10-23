export async function crearPlantillaExcel() {
  const { default: ExcelJS } = await import('exceljs')
  const libro = new ExcelJS.Workbook()
  const hoja = libro.addWorksheet('Extracto')
  hoja.columns = [
    { header: 'fecha', key: 'fecha', width: 18 },
    { header: 'referencia', key: 'referencia', width: 24 },
    { header: 'concepto', key: 'concepto', width: 55 },
    { header: 'importe', key: 'importe', width: 20 },
  ]
  hoja.views = [{ state: 'frozen', ySplit: 1 }]
  hoja.autoFilter = 'A1:D1'
  hoja.getRow(1).font = { bold: true, color: { argb: 'FFFFFFFF' } }
  hoja.getRow(1).fill = { type: 'pattern', pattern: 'solid', fgColor: { argb: 'FF163255' } }
  hoja.getColumn('fecha').numFmt = 'yyyy-mm-dd'
  hoja.getColumn('referencia').numFmt = '@'
  hoja.getColumn('importe').numFmt = '0.00;[Red]-0.00'
  hoja.getCell('A1').note = 'Fecha dentro del corte. Usa una fecha de Excel o texto AAAA-MM-DD / DD/MM/AAAA.'
  hoja.getCell('B1').note = 'Referencia opcional, hasta 100 caracteres. Formato texto para conservar ceros iniciales.'
  hoja.getCell('C1').note = 'Concepto obligatorio, hasta 300 caracteres.'
  hoja.getCell('D1').note = 'Entradas positivas y salidas negativas. Hasta dos decimales. Ingresa valores, sin fórmulas.'
  return libro.xlsx.writeBuffer()
}
