import { withPayload } from '@payloadcms/next/withPayload'
import type { NextConfig } from 'next'

// Read after this file is loaded, so it also covers a build or start outside AppHost.
process.env.NEXT_TELEMETRY_DISABLED = '1'

export default withPayload({
  poweredByHeader: false,
  // Otherwise `next dev` writes its own instructions into an AGENTS.md file.
  agentRules: false,
  experimental: { agentUpgrade: false },
  // The gate answers these paths itself.
  skipTrailingSlashRedirect: true,
  images: { unoptimized: true },
  // The gate writes one line per request, without the address.
  logging: false,
} satisfies NextConfig)
