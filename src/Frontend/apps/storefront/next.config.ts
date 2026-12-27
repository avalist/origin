import type { NextConfig } from 'next'

export default {
  // Workspace packages ship TypeScript source.
  transpilePackages: ['@origin/api-client', '@origin/ui'],
  poweredByHeader: false,
  // Otherwise `next dev` writes its own instructions into an AGENTS.md file.
  agentRules: false,
  experimental: { agentUpgrade: false },
} satisfies NextConfig
