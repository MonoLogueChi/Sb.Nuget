import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

const proxyTarget = 'http://localhost:5000'

export default defineConfig({
  plugins: [vue()],
  base: process.env.VITE_BASE_PATH || '/',
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: proxyTarget, changeOrigin: true },
      '/v3': { target: proxyTarget, changeOrigin: true },
      '/health': { target: proxyTarget, changeOrigin: true },
    },
  },
  build: {
    outDir: '../../Sb.Nuget/wwwroot',
    emptyOutDir: true,
  },
})
