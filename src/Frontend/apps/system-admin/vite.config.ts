import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // npm gives each workspace its own copy, and the bundle would otherwise hold one per importer.
  resolve: { dedupe: ['@hookform/resolvers'] },
  server: {
    port: 3002,
    strictPort: true,
    // The browser only sees its own origin. API_HTTP stays in this process and never reaches the bundle.
    proxy: { '/api': process.env.API_HTTP ?? 'http://localhost:5018' },
  },
  preview: { port: 3002, strictPort: true },
  test: { environment: 'jsdom', setupFiles: ['../../vitest.setup.ts'] },
})
