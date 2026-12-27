'use client'

import ErrorPage from './error'
import './globals.css'

/** Replaces the whole document when the root layout itself fails. */
export default function GlobalErrorPage(props: { error: unknown; retry: () => void }) {
  return (
    <html lang="th">
      <body>
        <main className="mx-auto max-w-xl px-5 py-12">
          <ErrorPage {...props} />
        </main>
      </body>
    </html>
  )
}
