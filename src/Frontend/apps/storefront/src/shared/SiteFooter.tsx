import { categoryName } from '@origin/storefront-view'

const groups = [
  {
    id: 'footer-categories',
    name: 'เลือกตามหมวด',
    links: ['coffee', 'craft_chocolate', 'tea', 'matcha'].map((code) => [
      `/products?category=${code}`,
      categoryName(code),
    ]),
  },
  {
    id: 'footer-discover',
    name: 'ค้นพบ',
    links: [
      ['/products', 'สินค้าทั้งหมด'],
      ['/new-releases', 'มาใหม่'],
      ['/brands', 'แบรนด์ทั้งหมด'],
    ],
  },
  {
    id: 'footer-learn',
    name: 'รู้จักรส',
    links: [
      ['/#process', 'รสมาจากไหน'],
      ['/#brew', 'วิธีชง'],
    ],
  },
]

/** The end of every page. It holds the links that the menu of a small screen has no room for. */
export const SiteFooter = () => (
  <footer className="rounded-panel bg-primary px-(--pad) pt-[clamp(2.5rem,5vw,5rem)] pb-[clamp(1.25rem,2.5vw,2.5rem)] text-sage-mist [--ring:var(--color-page-ivory)]">
    <div className="grid gap-x-[clamp(2rem,6vw,8rem)] gap-y-12 lg:grid-cols-[minmax(0,1fr)_auto]">
      <div>
        <p className="max-w-[32rem] text-[clamp(1.45rem,2.4vw,2.1rem)] leading-[1.5] font-medium text-page-ivory">
          <span className="inline-block">ที่ที่คนรักกาแฟ ชา และช็อกโกแลต</span>{' '}
          <span className="inline-block">ได้เจอแบรนด์ที่ยังไม่รู้จัก</span>
        </p>
        <a
          href="/for-brands"
          className="mt-7 inline-flex min-h-12 items-center rounded-pill border border-current px-6 font-medium text-page-ivory hover:bg-page-ivory/10"
        >
          มีแบรนด์ของตัวเอง ดูพื้นที่สำหรับแบรนด์
        </a>
      </div>
      <div className="grid grid-cols-2 gap-x-[clamp(1.5rem,4vw,4.5rem)] gap-y-8 sm:grid-cols-3">
        {groups.map(({ id, name, links }) => (
          <nav key={id} aria-labelledby={id}>
            <h2 id={id} className="mb-1 text-body">
              {name}
            </h2>
            <ul>
              {links.map(([href, label]) => (
                <li key={href}>
                  <a
                    href={href}
                    className="inline-flex min-h-11 items-center whitespace-nowrap text-page-ivory decoration-1 underline-offset-[0.45em] hover:underline"
                  >
                    {label}
                  </a>
                </li>
              ))}
            </ul>
          </nav>
        ))}
      </div>
    </div>
    {/* As wide as the panel at every size, so its size follows the panel and not the screen. */}
    <div className="@container mt-[clamp(3rem,7vw,7rem)]">
      <p
        aria-hidden="true"
        className="text-[13.5cqw] leading-[1.15] font-medium tracking-[-0.02em] whitespace-nowrap text-page-ivory"
      >
        Coffee Collective
      </p>
    </div>
  </footer>
)
