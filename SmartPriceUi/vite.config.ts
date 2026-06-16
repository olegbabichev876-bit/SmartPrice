import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
const API = "http://localhost:5158";

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/api":  { target: API, changeOrigin: true },
      "/hubs": { target: API, changeOrigin: true, ws: true },
    },
  },
})
