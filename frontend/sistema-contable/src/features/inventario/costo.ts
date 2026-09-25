export type CostoForm = { costoUnitario: string; moneda: 'GTQ' | 'USD'; tipoCambio: string }
export const costoInicial: CostoForm = { costoUnitario: '', moneda: 'GTQ', tipoCambio: '1' }
export const costoJson = (c: CostoForm) => ({ costoUnitario: Number(c.costoUnitario), moneda: c.moneda, tipoCambio: c.moneda === 'GTQ' ? 1 : Number(c.tipoCambio) })
