import { useSyncExternalStore } from 'react'

/** The same width as Tailwind's `lg`, where the page has room beside the fields. */
const query = '(width >= 64rem)'

const subscribe = (onChange: () => void) => {
  const media = window.matchMedia(query)
  media.addEventListener('change', onChange)
  return () => media.removeEventListener('change', onChange)
}

export const useIsWide = () =>
  useSyncExternalStore(subscribe, () => window.matchMedia(query).matches)
