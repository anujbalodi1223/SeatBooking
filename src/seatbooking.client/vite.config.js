import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const target = process.env.ASPNETCORE_URLS?.split(';')[0] ?? 'http://localhost:5005'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '^/api': {
        target,
        changeOrigin: true,
      },
      '^/uploads': {
        target,
        changeOrigin: true,
      },
    },
  },
})
