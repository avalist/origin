import type { ReactNode } from 'react'

const tones = {
  ok: 'bg-status-ok-bg text-status-ok',
  wait: 'bg-status-wait-bg text-status-wait',
  stop: 'bg-status-stop-bg text-status-stop',
  idle: 'text-muted-foreground inset-ring inset-ring-input',
}

export type StatusTone = keyof typeof tones

/** The state of a record in a word. The colour only helps to find it. */
export function Status({ tone, children }: { tone: StatusTone; children: ReactNode }) {
  return (
    <span
      className={`inline-block rounded-pill px-2.5 py-0.5 text-sm font-medium whitespace-nowrap ${tones[tone]}`}
    >
      {children}
    </span>
  )
}
