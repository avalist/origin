'use client'

import { usePathname } from 'next/navigation'

const links = [
  ['/products', 'สินค้าทั้งหมด'],
  ['/new-releases', 'มาใหม่'],
  ['/#process', 'Process'],
  ['/#brew', 'วิธีชง'],
] as const

/** The main menu. It runs in the browser too only because a layout on the server does not know the current page. */
export function SiteMenu() {
  const path = usePathname()
  return (
    <nav
      aria-label="เมนูหลัก"
      className="order-last flex w-full gap-x-[clamp(1.1rem,5.5vw,2rem)] md:order-none md:ml-[clamp(0.5rem,2vw,2.5rem)] md:w-auto md:gap-x-[clamp(1.25rem,2.2vw,2.25rem)]"
    >
      {links.map(([href, name]) => (
        <a
          key={href}
          href={href}
          aria-current={path === href ? 'page' : undefined}
          className="inline-flex min-h-11 items-center whitespace-nowrap decoration-1 underline-offset-[0.45em] hover:underline aria-[current]:font-medium aria-[current]:underline"
        >
          {name}
        </a>
      ))}
    </nav>
  )
}
