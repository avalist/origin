import type { Config } from 'payload'

/** Error names and codes are fixed words. Messages can hold content, SQL or addresses, so they are never logged. */
export function describeError(error: unknown) {
  const { name, code, cause } = (error ?? {}) as { name?: unknown; code?: unknown; cause?: unknown }
  const causeCode = (cause as { code?: unknown } | undefined)?.code
  return { error: word(name), code: word(code) ?? word(causeCode) }
}

const word = (value: unknown) =>
  typeof value === 'string' && /^\w{1,60}$/.test(value) ? value : undefined

export function writeLine(line: Record<string, unknown>) {
  process.stdout.write(`${JSON.stringify(line)}\n`)
}

/** Replaces everything that Payload would log with the name and code of the error. */
export const payloadLogger: Config['logger'] = {
  options: {
    level: 'error',
    base: undefined,
    hooks: {
      logMethod([first], method) {
        const error = (first as { err?: unknown } | undefined)?.err ?? first
        method.apply(this, [{ source: 'payload', ...describeError(error) }])
      },
    },
  },
}
