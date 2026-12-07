export type TemaKensei = 'azul' | 'rojo' | 'dorado' | 'guatemala'

const CLAVE_TEMA = 'kensei.tema.visual'
const TEMAS: TemaKensei[] = ['azul', 'rojo', 'dorado', 'guatemala']

export function leerTemaKensei(): TemaKensei {
  try {
    const valor = localStorage.getItem(CLAVE_TEMA)
    return TEMAS.includes(valor as TemaKensei) ? valor as TemaKensei : 'azul'
  } catch { return 'azul' }
}

export function aplicarTemaKensei(tema: TemaKensei) {
  document.documentElement.dataset.kenseiTema = tema
  try { localStorage.setItem(CLAVE_TEMA, tema) } catch { /* El tema sigue aplicado durante esta sesión. */ }
  window.dispatchEvent(new Event('kensei-tema-cambio'))
}

export function inicializarTemaKensei() {
  document.documentElement.dataset.kenseiTema = leerTemaKensei()
}

