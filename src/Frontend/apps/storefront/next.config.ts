import type { NextConfig } from 'next'

export default {
  // Workspace packages ship TypeScript source.
  transpilePackages: ['@origin/api-client', '@origin/storefront-view', '@origin/ui'],
  poweredByHeader: false,
  // Every visitor gets the metadata in the first <head>, also link previews that no list of bots knows.
  htmlLimitedBots: /.*/,
  // Images, links out and the way to a sign-in provider and back use the storefront's own address. No other path of the
  // API passes. `next build` stores the destination, so API_HTTP must be set for the build too.
  rewrites: () =>
    Promise.resolve(
      ['/api/v1/public/:path*', '/api/v1/consumer/providers/:path*'].map((source) => ({
        source,
        destination: `${process.env.API_HTTP ?? 'http://localhost:5018'}${source}`,
      })),
    ),
  // What visitors search for can be personal, and it is in the address. Only `next dev` logs requests.
  logging: { incomingRequests: { ignore: [/^\/products\?/] } },
  // Otherwise `next dev` writes its own instructions into an AGENTS.md file.
  agentRules: false,
  experimental: { agentUpgrade: false },
} satisfies NextConfig
