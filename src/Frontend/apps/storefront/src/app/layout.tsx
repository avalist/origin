import type { Metadata, Viewport } from 'next'
import Link from 'next/link'
import type { ReactNode } from 'react'
import './globals.css'

export const metadata: Metadata = {
  title: { default: 'หน้าร้าน | Coffee Collective', template: '%s | Coffee Collective' },
  description: 'หน้าร้าน Coffee Collective',
}

export const viewport: Viewport = { themeColor: '#fffdf9' }

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="th">
      <body>
        <div className="mx-auto max-w-5xl px-[clamp(1.25rem,5vw,5rem)]">
          <header className="border-b py-5">
            <Link href="/" className="inline-block">
              <span className="block text-xl font-semibold">Coffee Collective</span>
              <span className="block text-sm text-muted-foreground">หน้าร้าน</span>
            </Link>
          </header>
          <main className="py-12">{children}</main>
        </div>
      </body>
    </html>
  )
}
