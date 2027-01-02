import { textLink } from './consumer-forms'

export const savedPages = [
  ['/following', 'ที่ติดตาม'],
  ['/following/brands', 'ร้านที่ติดตาม'],
  ['/favorites', 'สินค้าที่บันทึก'],
] as const

/** The links to the three pages, or to the two others on one of them. */
export const SavedLinks = ({ current }: { current?: string }) => (
  <ul className="flex flex-wrap gap-x-6">
    {savedPages
      .filter(([href]) => href !== current)
      .map(([href, name]) => (
        <li key={href}>
          <a href={href} className={`inline-flex min-h-11 items-center ${textLink}`}>
            {name}
          </a>
        </li>
      ))}
  </ul>
)
