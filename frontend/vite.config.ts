import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import path from 'node:path'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: { '@': path.resolve(import.meta.dirname, './src') },
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': {
        target: process.env.VITE_API_TARGET ?? 'http://localhost:5293',
        changeOrigin: true,
      },
      '/hubs': {
        target: process.env.VITE_API_TARGET ?? 'http://localhost:5293',
        changeOrigin: true,
        ws: true,
      },
    },
  },
})
