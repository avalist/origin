'use client'

import { usePathname } from 'next/navigation'

const links = [
  ['/products', 'สินค้าทั้งหมด'],
  ['/new-releases', 'มาใหม่'],
  ['/brands', 'แบรนด์'],
  ['/#process', 'รสมาจากไหน'],
  ['/#brew', 'วิธีชง'],
] as const

/** As many as for a guest, so that they still fit. */
const signedInLinks = [
  ...links.slice(0, 3),
  ['/following', 'ที่ติดตาม'] as const,
  ...links.slice(3, 4),
]

/**
 * The main menu. Small screens have no room for the last link, which only leads to a part of the home page.
 *
 * It runs in the browser too only because a layout on the server does not know the current page.
 */
export function SiteMenu({ isSignedIn }: { isSignedIn: boolean }) {
  const path = usePathname()
  return (
    <nav
      aria-label="เมนูหลัก"
      className="order-last flex w-full gap-x-[clamp(0.5rem,17vw-2.9rem,2rem)] md:order-none md:ml-[clamp(0.5rem,2vw,2.5rem)] md:w-auto md:gap-x-[clamp(1rem,1.8vw,2.25rem)]"
    >
      {(isSignedIn ? signedInLinks : links).map(([href, name]) => (
        <a
          key={href}
          href={href}
          aria-current={path === href ? 'page' : undefined}
          className="inline-flex min-h-11 items-center whitespace-nowrap decoration-1 underline-offset-[0.45em] hover:underline aria-[current]:font-medium aria-[current]:underline max-lg:last:hidden"
        >
          {name}
        </a>
      ))}
    </nav>
  )
}
