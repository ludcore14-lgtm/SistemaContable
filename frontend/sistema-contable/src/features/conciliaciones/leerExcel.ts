export async function leerExcel(buffer: ArrayBuffer): Promise<{ nombre: string; filas: string[][] }[]> {
  const { default: ExcelJS } = await import('exceljs')
  const wb = new ExcelJS.Workbook(); await wb.xlsx.load(buffer)
  return wb.worksheets.map(ws => {
    if (ws.rowCount > 1001 || ws.columnCount > 100) throw new Error('Máximo 1000 movimientos y 100 columnas por hoja.')
    const filas: string[][] = []
    ws.eachRow(row => {
      const valores: string[] = []
      for (let i = 1; i <= ws.columnCount; i++) {
        const cell = row.getCell(i)
        if (cell.type === ExcelJS.ValueType.Formula) throw new Error('El archivo contiene fórmulas. Exportá valores antes de cargarlo.')
        valores.push(cell.value instanceof Date ? cell.value.toISOString().slice(0, 10) : cell.text)
      }
      filas.push(valores)
    })
    return { nombre: ws.name, filas }
  })
}
