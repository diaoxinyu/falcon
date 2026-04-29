import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

const isElectron = process.env.ELECTRON === 'true'

export default defineConfig({
  base: isElectron ? './' : '/',
  plugins: [react(), tailwindcss()],
  server: {
    port: 3000,
    proxy: {
      '/api': {
        target: 'http://localhost:5109',
        changeOrigin: true,
      },
    },
  },
  build: {
    outDir: 'dist',
  },
})
