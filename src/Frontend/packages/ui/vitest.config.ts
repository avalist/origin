import { resolve } from 'node:path'
import { defineConfig } from 'vitest/config'

const frontend = resolve(import.meta.dirname, '../..')

export default defineConfig({
  // The token test also reads DESIGN.md, which is outside the npm workspace.
  server: { fs: { allow: [frontend, resolve(frontend, '../../DESIGN.md')] } },
  test: {
    environment: 'jsdom',
    setupFiles: ['../../vitest.setup.ts'],
    // The token test reads styles.css, which Vitest otherwise replaces with an empty file.
    css: true,
  },
})
