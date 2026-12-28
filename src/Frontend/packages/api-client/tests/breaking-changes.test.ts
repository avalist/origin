import { readFile } from 'node:fs/promises'
import { beforeAll, expect, test } from 'vitest'
import { findBreakingChanges } from '../scripts/breaking-changes.mjs'

type Schema = { type?: unknown; required?: string[]; properties: Record<string, unknown> }
type Document = {
  paths: Record<string, Record<string, unknown>>
  components: { schemas: Record<string, Schema> }
}

const status = '/api/v1/platform/status'
let base: Document

/** Starts from the real snapshot and adds a request body, which no endpoint has yet. */
beforeAll(async () => {
  base = JSON.parse(
    await readFile(new URL('../openapi/v1.json', import.meta.url), 'utf8'),
  ) as Document
  base.components.schemas.Sample = {
    type: 'object',
    required: ['email'],
    properties: { email: { type: 'string' } },
  }
  const content = { 'application/json': { schema: { $ref: '#/components/schemas/Sample' } } }
  base.paths['/api/v1/samples'] = {
    post: { requestBody: { required: true, content }, responses: { 200: { description: 'OK' } } },
  }
})

function compare(change: (document: Document) => void) {
  const revision = structuredClone(base)
  change(revision)
  return findBreakingChanges(base, revision)
}

const schema = (document: Document, name: string) => document.components.schemas[name]!

test.each<[string, string, (document: Document) => void]>([
  ['removed path', 'api-path-removed', (d) => delete d.paths[status]],
  [
    'new required request property',
    'phone',
    (d) => {
      schema(d, 'Sample').properties.phone = { type: 'string' }
      schema(d, 'Sample').required!.push('phone')
    },
  ],
])('rejects a %s', (_, reported, change) => {
  expect(compare(change)).toContain(reported)
})

test('accepts an optional request property', () => {
  const change = (document: Document) => {
    schema(document, 'Sample').properties.nickname = { type: ['null', 'string'] }
  }
  expect(compare(change)).toBeUndefined()
})

test('fails on a document that cannot be read', () => {
  expect(() => findBreakingChanges(base, 'not a document')).toThrow('could not compare')
})
