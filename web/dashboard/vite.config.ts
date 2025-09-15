import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react-swc'

const backend = 'http://localhost:5093'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': { target: backend, changeOrigin: true, secure: false },
      '/hubs': {
        target: backend,
        changeOrigin: true,
        secure: false,
        ws: true
      },
    }
  }
})
