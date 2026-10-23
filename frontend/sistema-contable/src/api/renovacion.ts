export function debeRenovar(expira: number, actividad: number, ahora: number): boolean {
  return expira > ahora && expira - ahora <= 180000 && ahora - actividad <= 300000
}
