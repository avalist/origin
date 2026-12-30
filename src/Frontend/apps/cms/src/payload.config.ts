import { resolve } from 'node:path'
import { postgresAdapter } from '@payloadcms/db-postgres'
import { buildConfig } from 'payload'
import { payloadLogger } from './log'
import { isServiceKey, keyHeader } from './service-key'
import { storefrontContents } from './storefront-contents'

const nobody = () => false

export default buildConfig({
  secret: process.env.PAYLOAD_SECRET ?? '',
  telemetry: false,
  logger: payloadLogger,
  graphQL: { disable: true },
  typescript: { autoGenerate: false },
  admin: { user: 'services' },
  db: postgresAdapter({
    // The address and login come from PGHOST, PGPORT, PGDATABASE, PGUSER and PGPASSWORD.
    pool: { max: 10, connectionTimeoutMillis: 5_000 },
    idType: 'uuid',
    blocksAsJSON: true,
    // Only the migration step changes the schema.
    push: false,
    disableCreateDatabase: true,
    migrationDir: resolve(process.cwd(), 'src/migrations'),
  }),
  collections: [
    {
      // Payload adds a users collection with an open first registration unless one is declared.
      slug: 'services',
      auth: {
        disableLocalStrategy: true,
        strategies: [
          {
            name: 'service-key',
            authenticate: ({ headers }) => ({
              user: isServiceKey(headers.get(keyHeader))
                ? { id: 'api', collection: 'services' }
                : null,
            }),
          },
        ],
      },
      access: { create: nobody, read: nobody, update: nobody, delete: nobody, admin: nobody },
      endpoints: false,
      lockDocuments: false,
      fields: [],
    },
    storefrontContents,
  ],
})
