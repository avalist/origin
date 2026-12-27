import { existsSync } from 'node:fs'
import { dirname, relative, resolve, sep } from 'node:path'

const root = resolve(import.meta.dirname, '..')
const layers = ['app', 'features', 'shared']

/** Splits a path into its workspace (such as apps/system-admin) and, inside src, its layer and feature. */
function locate(path) {
  const parts = relative(root, path).split(sep)
  const layer = parts[2] === 'src' && layers.includes(parts[3]) ? parts[3] : undefined
  return { workspace: parts.slice(0, 2).join('/'), layer, feature: parts[4] }
}

function isAllowed(from, to) {
  // Repository files such as DESIGN.md are not code of any workspace.
  if (to.workspace.startsWith('..')) return true
  // Another workspace is reached by its package name, never by a path into its files.
  if (from.workspace !== to.workspace) return false
  if (!from.workspace.startsWith('apps/') || !from.layer || from.layer === 'app') return true
  if (to.layer === 'shared') return true
  return from.layer === 'features' && to.layer === 'features' && from.feature === to.feature
}

const isApp = (packageName) => existsSync(resolve(root, 'apps', packageName, 'package.json'))

/**
 * Inside an app, `app` may import anything, a feature may import itself and `shared`, and `shared` only itself.
 * No workspace may import an app.
 */
export default {
  meta: {
    type: 'problem',
    schema: [],
    messages: { forbidden: '{{from}} cannot import {{to}}.' },
  },
  create(context) {
    function check(node, source) {
      const specifier =
        source?.value ?? (source?.quasis?.length === 1 ? source.quasis[0].value.cooked : undefined)
      if (typeof specifier !== 'string') return

      const path = specifier.split('?')[0]
      const packageName = /^@origin\/([^/]+)/.exec(path)?.[1]
      const allowed = path.startsWith('.')
        ? isAllowed(locate(context.filename), locate(resolve(dirname(context.filename), path)))
        : !packageName || !isApp(packageName)
      if (allowed) return

      const from = relative(root, context.filename).split(sep).join('/')
      context.report({ node, messageId: 'forbidden', data: { from, to: specifier } })
    }

    return {
      ImportDeclaration: (node) => check(node, node.source),
      ExportNamedDeclaration: (node) => check(node, node.source),
      ExportAllDeclaration: (node) => check(node, node.source),
      ImportExpression: (node) => check(node, node.source),
      TSImportType: (node) => check(node, node.source),
    }
  },
}
