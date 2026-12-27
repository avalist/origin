import { spawnSync } from 'node:child_process'
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const oasdiff = fileURLToPath(import.meta.resolve('@oasdiff/oasdiff/bin/oasdiff.js'))
// The default severity lets an optional response property, such as `errors`, disappear unnoticed.
const severityLevels = fileURLToPath(new URL('../openapi/severity-levels.txt', import.meta.url))

/**
 * Compares two OpenAPI documents.
 * @param {unknown} base
 * @param {unknown} revision
 * @returns {string | undefined} The breaking changes, or undefined when there are none.
 */
export function findBreakingChanges(base, revision) {
  const directory = mkdtempSync(join(tmpdir(), 'origin-api-compat-'))
  try {
    const [basePath, revisionPath] = Object.entries({ base, revision }).map(([name, document]) => {
      const path = join(directory, `${name}.json`)
      writeFileSync(path, JSON.stringify(document, withoutDeprecation))
      return path
    })
    const result = spawnSync(
      process.execPath,
      [
        oasdiff,
        'breaking',
        basePath,
        revisionPath,
        '--fail-on',
        'ERR',
        '--severity-levels',
        severityLevels,
      ],
      { encoding: 'utf8' },
    )
    if (result.status === 0) return undefined
    if (result.status === 1) return result.stdout
    throw new Error(`oasdiff could not compare the documents.\n${result.error ?? result.stderr}`)
  } finally {
    rmSync(directory, { recursive: true, force: true })
  }
}

/** oasdiff accepts removing anything that was deprecated first. Clients would still break, so hide the markers. */
function withoutDeprecation(key, value) {
  const isMarker =
    (key === 'deprecated' && typeof value === 'boolean') ||
    (key === 'x-sunset' && typeof value === 'string')
  return isMarker ? undefined : value
}
