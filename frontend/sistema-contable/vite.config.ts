import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  define: { __KENSEI_BUILD__: JSON.stringify(new Date().toISOString()) },
})
