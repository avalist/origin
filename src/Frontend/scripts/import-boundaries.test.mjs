import { strict as assert } from 'node:assert'
import { resolve } from 'node:path'
import { test } from 'node:test'
import { Linter } from 'eslint'
import tseslint from 'typescript-eslint'
import rule from './import-boundaries.mjs'

const linter = new Linter({ cwd: resolve(import.meta.dirname, '..') })
const config = {
  files: ['**/*.ts'],
  languageOptions: { parser: tseslint.parser },
  plugins: { architecture: { rules: { boundaries: rule } } },
  rules: { 'architecture/boundaries': 'error' },
}
const portal = 'apps/roaster-portal/src'

for (const [filename, source, forbidden] of [
  // Between features
  [`${portal}/features/one/page.ts`, "import '../two/api'", true],
  [`${portal}/features/one/page.ts`, "import '../../shared/api'", false],
  // Between layers
  [`${portal}/shared/api.ts`, "import '../features/one/api'", true],
  [`${portal}/app/App.ts`, "import '../features/one/page'", false],
  // Between workspaces
  [`${portal}/app/App.ts`, "import '@origin/system-admin'", true],
  [`${portal}/app/App.ts`, "import '@origin/ui'", false],
]) {
  test(`${forbidden ? 'blocks' : 'allows'} ${source} in ${filename}`, () => {
    const results = linter.verify(source, config, { filename })
    assert.deepEqual(
      results.map(({ ruleId }) => ruleId),
      forbidden ? ['architecture/boundaries'] : [],
    )
  })
}
