import { useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { createPortal } from 'react-dom'

/** Wide enough for the wide layout of the storefront. */
const desktopWidth = 1180
const phoneWidth = 390

/**
 * A page of its own, so that what customers see gets its own styles and width instead of those of the portal. With a
 * `device` it has the width of that screen, and is drawn smaller where there is less room. Without one it is as wide as
 * its place.
 */
export function StorefrontFrame({
  title,
  device,
  children,
}: {
  title: string
  device?: 'desktop' | 'phone'
  children: ReactNode
}) {
  const box = useRef<HTMLDivElement>(null)
  const [room, setRoom] = useState(0)
  const [root, setRoot] = useState<HTMLElement | null>()
  useLayoutEffect(() => {
    const element = box.current!
    const measure = () => setRoom(element.clientWidth)
    measure()
    const observer = new ResizeObserver(measure)
    observer.observe(element)
    return () => observer.disconnect()
  }, [])

  const width =
    device === 'phone' ? phoneWidth : device === 'desktop' ? Math.max(desktopWidth, room) : room
  const scale = room ? Math.min(1, room / width) : 1
  return (
    <div
      ref={box}
      className="relative h-[80dvh] overflow-clip rounded-plate border bg-ivory-cream-floor"
    >
      <iframe
        src="/storefront-frame.html"
        title={title}
        className="absolute top-0 left-1/2 origin-top bg-background"
        style={{ width, height: `${100 / scale}%`, transform: `translateX(-50%) scale(${scale})` }}
        onLoad={({ currentTarget }) =>
          setRoot(currentTarget.contentDocument?.getElementById('root'))
        }
      />
      {root && createPortal(children, root)}
    </div>
  )
}
