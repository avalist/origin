import { readFile } from 'node:fs/promises'
import { beforeAll, expect, test } from 'vitest'
import { findBreakingChanges } from '../scripts/breaking-changes.mjs'

type Schema = { type?: unknown; required?: string[]; properties: Record<string, unknown> }
type Document = {
  paths: Record<string, Record<string, unknown>>
  components: { schemas: Record<string, Schema> }
}

const status = '/api/v1/platform/status'
const deprecated = '/api/v1/deprecated'
const retired = '/api/v1/retired'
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
  const operation = { deprecated: true, responses: { 200: { description: 'OK' } } }
  base.paths[deprecated] = { get: operation }
  base.paths[retired] = { get: { ...operation, 'x-sunset': '2026-01-01' } }
  base.components.schemas.PlatformStatusResponse!.properties.name = {
    type: 'string',
    deprecated: true,
  }
})

function compare(change: (document: Document) => void) {
  const revision = structuredClone(base)
  change(revision)
  return findBreakingChanges(base, revision)
}

const schema = (document: Document, name: string) => document.components.schemas[name]!

function removeProperty(document: Document, name: string, property: string) {
  const target = schema(document, name)
  expect(target.properties).toHaveProperty(property)
  delete target.properties[property]
  target.required = target.required?.filter((required) => required !== property)
}

test.each<[string, string, (document: Document) => void]>([
  ['removed path', 'api-path-removed', (d) => delete d.paths[status]],
  ['removed deprecated path', 'api-path-removed', (d) => delete d.paths[deprecated]],
  ['path removed after its sunset date', 'api-path-removed', (d) => delete d.paths[retired]],
  [
    'removed deprecated property',
    'name',
    (d) => removeProperty(d, 'PlatformStatusResponse', 'name'),
  ],
  [
    'removed response property',
    'apiVersion',
    (d) => removeProperty(d, 'PlatformStatusResponse', 'apiVersion'),
  ],
  ['removed problem code', 'code', (d) => removeProperty(d, 'ApiProblem', 'code')],
  ['removed optional field errors', 'errors', (d) => removeProperty(d, 'ApiProblem', 'errors')],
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

test.each<[string, (document: Document) => void]>([
  ['identical document', () => {}],
  ['new path', (d) => (d.paths['/api/v1/extra'] = structuredClone(d.paths[status]!))],
  [
    'optional request property',
    (d) => (schema(d, 'Sample').properties.nickname = { type: ['null', 'string'] }),
  ],
  [
    'optional response property',
    (d) => (schema(d, 'PlatformStatusResponse').properties.note = { type: ['null', 'string'] }),
  ],
])('accepts an %s', (_, change) => {
  expect(compare(change)).toBeUndefined()
})

test('fails on a document that cannot be read', () => {
  expect(() => findBreakingChanges(base, 'not a document')).toThrow('could not compare')
})
