import type { Cuenta } from './types.ts'

export function descendientes(cuentas: Cuenta[], id: string): Set<string> {
  const result = new Set([id])
  const pending = [id]
  while (pending.length) {
    const parent = pending.pop()
    for (const cuenta of cuentas) {
      if (cuenta.cuentaPadreId === parent && !result.has(cuenta.id)) {
        result.add(cuenta.id)
        pending.push(cuenta.id)
      }
    }
  }
  return result
}

// Ancestors remain visible when a descendant matches the search or status filter.
export function filasVisibles(cuentas: Cuenta[], query: string, soloActivas: boolean, collapsed: Set<string>) {
  const sorted = [...cuentas].sort((a, b) => a.codigo.localeCompare(b.codigo, 'es', { numeric: true }))
  const byId = new Map(sorted.map(c => [c.id, c]))
  const included = new Set<string>()
  const search = query.trim().toLocaleLowerCase('es')
  for (const cuenta of sorted) {
    if ((!soloActivas || cuenta.activa) && `${cuenta.codigo} ${cuenta.nombre}`.toLocaleLowerCase('es').includes(search)) {
      let current: Cuenta | undefined = cuenta
      const visited = new Set<string>()
      while (current && !visited.has(current.id)) {
        visited.add(current.id)
        included.add(current.id)
        current = current.cuentaPadreId ? byId.get(current.cuentaPadreId) : undefined
      }
    }
  }
  const rows: { cuenta: Cuenta; depth: number; hasChildren: boolean }[] = []
  const visited = new Set<string>()
  function visit(cuenta: Cuenta, depth: number) {
    if (visited.has(cuenta.id)) return
    visited.add(cuenta.id)
    const children = sorted.filter(c => c.cuentaPadreId === cuenta.id)
    if (included.has(cuenta.id)) rows.push({ cuenta, depth, hasChildren: children.length > 0 })
    for (const child of children) {
      if (!search && collapsed.has(cuenta.id)) {
        for (const id of descendientes(cuentas, child.id)) visited.add(id)
      } else visit(child, depth + 1)
    }
  }
  sorted.filter(c => !c.cuentaPadreId || !byId.has(c.cuentaPadreId)).forEach(c => visit(c, 0))
  // Also display malformed cycles instead of silently losing accounts.
  sorted.forEach(c => { if (!visited.has(c.id)) visit(c, 0) })
  return rows
}
