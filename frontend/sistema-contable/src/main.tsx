import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import { inicializarTemaKensei } from './features/seguridad/temaKensei'
import App from './App.tsx'
import EstadoPwa from './components/EstadoPwa'
import './pwa.css'
import './temas-kensei.css'
import './features/seguridad/login-responsive.css'
import './features/seguridad/login-reference-v8.css'

inicializarTemaKensei()

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
    <EstadoPwa />
  </StrictMode>,
)


