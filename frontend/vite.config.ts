import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Cổng API backend khi chạy ở máy (xem README mục 3)
const API_TARGET = process.env.VITE_API_TARGET ?? 'http://localhost:5080'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      // Chuyển /api sang backend để không vướng CORS khi dev
      '/api': {
        target: API_TARGET,
        changeOrigin: true,
      },
    },
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    // exceljs (~1MB) chỉ tải khi mở chức năng import Excel, không nằm trong bundle đầu vào
    chunkSizeWarningLimit: 1200,
  },
})
