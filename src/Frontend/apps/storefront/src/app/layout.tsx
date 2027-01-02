import { fitCovers } from '@origin/storefront-view'
import { Input } from '@origin/ui'
import type { Metadata, Viewport } from 'next'
import { cookies } from 'next/headers'
import type { ReactNode } from 'react'
import { sessionCookie } from '../shared/consumer-cookies'
import { SiteFooter } from '../shared/SiteFooter'
import { SiteMenu } from '../shared/SiteMenu'
import './globals.css'

export const metadata: Metadata = {
  title: { default: 'Coffee Collective', template: '%s | Coffee Collective' },
  description: 'พื้นที่ค้นพบแบรนด์กาแฟ ชา มัทฉะ และคราฟต์ช็อกโกแลตอิสระ',
  // Until R1-FS14 decides about indexing.
  robots: { index: false, follow: false },
}

export const viewport: Viewport = { themeColor: '#fffdf9' }

/** Each page brings its own main content, with the ID `content`. Links are plain, so that no page is kept or fetched early. */
export default async function RootLayout({ children }: { children: ReactNode }) {
  // Only chooses the links. The pages behind them ask the API who is signed in.
  const isSignedIn = (await cookies()).has(sessionCookie)
  return (
    <html lang="th">
      <body className="flex min-h-dvh flex-col">
        {/* Before any image, so that a cover does not change after it is shown. */}
        <script dangerouslySetInnerHTML={{ __html: `(${fitCovers.toString()})()` }} />
        <a
          href="#content"
          className="sr-only z-10 rounded-pill bg-primary px-5 py-3 text-primary-foreground focus:not-sr-only focus:fixed focus:top-4 focus:left-4 focus:px-5 focus:py-3"
        >
          ข้ามไปเนื้อหา
        </a>
        <header className="mx-auto flex min-h-[4.75rem] w-full max-w-[120rem] flex-wrap items-center gap-x-2 gap-y-1 px-(--gut) pt-2 pb-1 leading-[1.4] md:flex-nowrap xl:gap-x-4 md:py-2">
          <p className="grid lg:flex lg:items-baseline lg:gap-x-3">
            <a href="/" className="text-xl font-semibold whitespace-nowrap lg:text-2xl">
              Coffee Collective
            </a>
            <span className="text-sm whitespace-nowrap text-muted-foreground">เว็บไซต์ตัวอย่าง</span>
          </p>
          <SiteMenu isSignedIn={isSignedIn} />
          {/* Only the words are sent, so a new search starts without filters. */}
          <form
            action="/products"
            role="search"
            className="relative ml-auto min-w-20 flex-1 max-[22rem]:order-1 md:max-w-[22rem]"
          >
            <Input
              type="search"
              name="q"
              aria-label="ค้นหาสินค้า"
              placeholder="ชื่อ รส หรือแบรนด์"
              maxLength={100}
              autoComplete="off"
              enterKeyHint="search"
              className="min-h-11 pr-4 pl-11 text-ellipsis"
            />
            <button
              type="submit"
              aria-label="ค้นหา"
              className="absolute top-0 left-0.5 grid size-11 place-items-center rounded-pill focus-visible:-outline-offset-4"
            >
              <svg
                viewBox="0 0 24 24"
                aria-hidden="true"
                className="size-5 fill-none stroke-current stroke-[1.75]"
                strokeLinecap="round"
              >
                <circle cx="11" cy="11" r="6.5" />
                <path d="m16 16 4.5 4.5" />
              </svg>
            </button>
          </form>
          <a
            href="/for-brands"
            className="hidden min-h-11 items-center whitespace-nowrap decoration-1 underline-offset-[0.45em] hover:underline xl:inline-flex"
          >
            สำหรับแบรนด์
          </a>
          <a
            href={isSignedIn ? '/account' : '/sign-in'}
            className="inline-flex min-h-11 min-w-11 items-center max-[22rem]:ml-auto justify-center gap-2 whitespace-nowrap decoration-1 underline-offset-[0.45em] hover:underline"
          >
            <svg
              viewBox="0 0 24 24"
              aria-hidden="true"
              className="size-5 shrink-0 fill-none stroke-current stroke-[1.75]"
              strokeLinecap="round"
            >
              <circle cx="12" cy="8" r="4" />
              <path d="M4.5 20c.8-3.6 3.8-5.5 7.5-5.5s6.7 1.9 7.5 5.5" />
            </svg>
            <span className="max-xl:sr-only">{isSignedIn ? 'บัญชีของฉัน' : 'เข้าสู่ระบบ'}</span>
          </a>
        </header>
        <div className="grow">{children}</div>
        <div className="mx-auto w-full max-w-[120rem] px-(--inset) pb-(--inset)">
          <SiteFooter />
        </div>
      </body>
    </html>
  )
}
