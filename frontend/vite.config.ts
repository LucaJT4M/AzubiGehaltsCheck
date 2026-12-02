import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Adresse des Backends: von Aspire per Umgebungsvariable, sonst lokaler Standard-Port
const apiUrl =
  process.env.services__api__https__0 ??
  process.env.services__api__http__0 ??
  'http://localhost:5155'

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': {
        target: apiUrl,
        changeOrigin: true,
        secure: false, // lokales Entwicklungszertifikat akzeptieren
      },
    },
  },
})