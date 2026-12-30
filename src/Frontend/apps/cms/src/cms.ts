import type { EventEmitter } from 'node:events'
import { getPayload } from 'payload'
import { describeError, writeLine } from './log'
import config from './payload.config'

type Pool = EventEmitter & { query: (sql: string) => Promise<unknown> }

const watched = new WeakSet<Pool>()

/** Starts Payload on the first call. Throws while the database cannot be reached, and tries again on the next call. */
export async function getCms() {
  const payload = await getPayload({ config })
  const { pool } = payload.db as unknown as { pool: Pool }
  if (!watched.has(pool)) {
    watched.add(pool)
    // Without a listener a lost connection counts as an uncaught error, and Next.js prints the database's message.
    const report = (error: unknown) => writeLine({ source: 'database', ...describeError(error) })
    pool.on('error', report)
    pool.on('connect', (client: EventEmitter) => client.on('error', report))
  }
  return { config: payload.config, pool }
}
