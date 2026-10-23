export type FilaImportada = { fecha: string; referencia: string; concepto: string; importe: string }
export function leerCsv(texto: string): string[][] {
  texto = texto.replace(/^\uFEFF/, '')
  const primera = texto.split(/\r?\n/)[0]
  const separador = primera.includes(';') ? ';' : ','
  const filas: string[][] = []; let fila: string[] = [], valor = '', comillas = false
  for (let i = 0; i < texto.length; i++) {
    const c = texto[i]
    if (c === '"') { if (comillas && texto[i + 1] === '"') { valor += '"'; i++ } else if (comillas || valor === '') comillas = !comillas; else throw new Error('Comillas inválidas en el CSV.') }
    else if (!comillas && c === separador) { fila.push(valor); valor = '' }
    else if (!comillas && (c === '\n' || c === '\r')) { if (c === '\r' && texto[i + 1] === '\n') i++; fila.push(valor); if (fila.some(v => v.trim())) filas.push(fila); fila = []; valor = '' }
    else valor += c
  }
  if (comillas) throw new Error('El CSV contiene comillas sin cerrar.')
  fila.push(valor); if (fila.some(v => v.trim())) filas.push(fila)
  if (filas.length > 1001) throw new Error('Máximo 1000 movimientos por archivo.')
  return filas
}
export function validarFila(fila: string[], columnas: number[], desde: string, hasta: string): FilaImportada {
  const [f, r, c, i] = columnas.map(n => (fila[n] ?? '').trim())
  const partes = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(f)
  const fecha = partes ? `${partes[3]}-${partes[2]}-${partes[1]}` : f
  if (!/^\d{4}-\d{2}-\d{2}$/.test(fecha) || !Number.isFinite(Date.parse(fecha + 'T00:00:00Z')) || new Date(fecha + 'T00:00:00Z').toISOString().slice(0, 10) !== fecha) throw new Error('Fecha inválida; usa AAAA-MM-DD o DD/MM/AAAA.')
  if (!desde || !hasta || fecha < desde || fecha > hasta) throw new Error('Fecha fuera del corte seleccionado.')
  if (!c || c.length > 300 || r.length > 100) throw new Error('Concepto obligatorio (máximo 300 caracteres) y referencia de hasta 100.')
  const importe = i.replace(',', '.')
  if (!/^-?\d{1,16}(?:\.\d{1,2})?$/.test(importe)) throw new Error('Importe inválido: sin separadores de miles, con hasta dos decimales.')
  const [entero, decimal = ''] = importe.split('.')
  const centavos = BigInt(entero) * 100n + BigInt(decimal.padEnd(2, '0')) * (importe.startsWith('-') ? -1n : 1n)
  if (centavos === 0n || centavos > 999999999999999999n || centavos < -999999999999999999n) throw new Error('Importe cero o fuera del límite contable.')
  const absoluto = centavos < 0n ? -centavos : centavos
  return { fecha, referencia: r, concepto: c, importe: `${centavos < 0n ? '-' : ''}${absoluto / 100n}.${(absoluto % 100n).toString().padStart(2, '0')}` }
}
export function claveMovimiento(f: FilaImportada): string {
  const m = /^(-?)(\d+)(?:[.,](\d{1,2}))?$/.exec(f.importe.trim())
  const importe = m ? `${m[1]}${BigInt(m[2])}.${(m[3] ?? '').padEnd(2, '0')}` : f.importe
  return JSON.stringify([f.fecha, f.referencia.trim().toLowerCase(), f.concepto.trim().toLowerCase(), importe])
}
