/** The API has no page after this one. */
const last = 500

const linkClass =
  'grid min-h-11 min-w-11 place-items-center rounded-pill px-3 underline-offset-4 hover:underline'

/** Numbered pages as plain links. Nothing is shown for a single page. */
export function Pages({
  page,
  pageCount,
  addressOf,
}: {
  page: number
  pageCount: number
  addressOf: (page: number) => string
}) {
  const count = Math.min(pageCount, last)
  if (count < 2) return null
  // The first, the last, and those around the current one.
  const shown = Array.from({ length: count }, (_, index) => index + 1).filter(
    (number) => number === 1 || number === count || Math.abs(number - page) <= 1,
  )
  return (
    <nav aria-label="หน้าของรายการ" className="mt-12">
      <ul className="flex flex-wrap items-center justify-center gap-1">
        {page > 1 && (
          <li>
            <a href={addressOf(page - 1)} rel="prev" className={linkClass}>
              ก่อนหน้า
            </a>
          </li>
        )}
        {shown.map((number, index) => (
          <li key={number} className="flex items-center gap-1">
            {number - (shown[index - 1] ?? 0) > 1 && <span aria-hidden="true">…</span>}
            <a
              href={addressOf(number)}
              aria-label={`หน้า ${number}`}
              aria-current={number === page ? 'page' : undefined}
              className={`${linkClass} aria-[current]:bg-foreground aria-[current]:font-medium aria-[current]:text-background`}
            >
              {number}
            </a>
          </li>
        ))}
        {page < count && (
          <li>
            <a href={addressOf(page + 1)} rel="next" className={linkClass}>
              ถัดไป
            </a>
          </li>
        )}
      </ul>
    </nav>
  )
}
