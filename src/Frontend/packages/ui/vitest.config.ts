import { resolve } from 'node:path'
import { defineConfig } from 'vitest/config'

const frontend = resolve(import.meta.dirname, '../..')
const design = resolve(frontend, '../../DESIGN.md')

export default defineConfig({
  // The token test also reads DESIGN.md, which is outside the npm workspace. Vite checks the path with its query too.
  server: { fs: { allow: [frontend, design, `${design}?raw`] } },
  test: {
    environment: 'jsdom',
    setupFiles: ['../../vitest.setup.ts'],
    // The token test reads styles.css, which Vitest otherwise replaces with an empty file.
    css: true,
  },
})
