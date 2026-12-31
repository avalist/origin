import type { Metadata, Viewport } from 'next'
import type { ReactNode } from 'react'
import './globals.css'

export const metadata: Metadata = {
  title: { default: 'หน้าร้าน | Coffee Collective', template: '%s | Coffee Collective' },
  description: 'หน้าร้าน Coffee Collective',
  // Until R1-FS14 decides about indexing.
  robots: { index: false, follow: false },
}

export const viewport: Viewport = { themeColor: '#fffdf9' }

/** Each page brings its own main content, with the ID `content`. Links are plain, so that no page is kept or fetched early. */
export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="th">
      <body className="flex min-h-dvh flex-col">
        <a
          href="#content"
          className="sr-only z-10 rounded-pill bg-primary px-5 py-3 text-primary-foreground focus:not-sr-only focus:fixed focus:top-4 focus:left-4 focus:px-5 focus:py-3"
        >
          ข้ามไปเนื้อหา
        </a>
        <header className="mx-auto flex w-full max-w-[90rem] flex-wrap items-baseline gap-x-3 px-[clamp(1.25rem,5vw,5rem)] py-3 leading-[1.4]">
          <a href="/" className="text-xl font-semibold whitespace-nowrap lg:text-2xl">
            Coffee Collective
          </a>
          <span className="text-sm whitespace-nowrap text-muted-foreground">เว็บไซต์ตัวอย่าง</span>
        </header>
        <div className="grow">{children}</div>
        <div className="mx-auto w-full max-w-[90rem] px-[clamp(0.5rem,1.2vw,1rem)] pb-[clamp(0.5rem,1.2vw,1rem)]">
          <footer className="space-y-6 rounded-panel bg-primary px-[clamp(1.25rem,5vw,5rem)] pt-[clamp(3rem,6vw,5.5rem)] pb-10 text-sage-mist">
            <p
              aria-hidden="true"
              className="text-[clamp(1.9rem,10.5vw,6rem)] leading-[1.2] font-medium tracking-[-0.02em] whitespace-nowrap text-page-ivory"
            >
              Coffee Collective
            </p>
            <p className="max-w-[46rem]">
              <strong className="font-medium text-page-ivory">ทุกร้านในเว็บไซต์นี้เป็นตัวอย่าง</strong> ชื่อร้าน
              สินค้า ราคา ภาพ และข้อมูลผู้ขายเป็นข้อมูลสมมติ ยังสั่งซื้อจริงไม่ได้
            </p>
          </footer>
        </div>
      </body>
    </html>
  )
}
