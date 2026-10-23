// Solo presentación: no convierte cadenas decimales a números ni modifica cálculos.
export function sinCerosDecimales(value: string | number | null | undefined): string {
  const texto = value == null ? '' : String(value)
  if (!/^-?[\d,]+\.\d+$/.test(texto)) return texto
  const limpio = texto.replace(/0+$/, '').replace(/\.$/, '')
  return /^-0(?:\.0*)?$/.test(limpio) ? '0' : limpio
}

