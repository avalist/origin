import { CampaignPreview, fitCovers, Storefront } from '@origin/storefront-view'
import { Pencil } from 'lucide-react'
import { useEffect, useRef, type ReactNode } from 'react'
import { flushSync } from 'react-dom'
import { createRoot } from 'react-dom/client'
import {
  imageUrl,
  readMessage,
  sendMessage,
  type EditablePart,
  type FramePage,
  type FrameReport,
  type FrameUpdate,
} from './shared/frame-messages'
import './storefront-frame.css'

// A page of its own, so that the storefront gets its own styles and screen width instead of those of the portal. It
// reads nothing itself, and shows only what the page around it sends.
fitCovers()
const root = createRoot(document.getElementById('root')!)
const report = (message: FrameReport) => sendMessage(window.parent, message)

function LivePage({ view, parts = {} }: FramePage) {
  const openId = Object.keys(parts).find((id) => parts[id]?.isOpen)
  return (
    <Storefront
      view={view}
      imageUrl={imageUrl}
      coverUrl={(id) => `/api/v1/brand/storefront/products/${id}/cover`}
      wrapPart={(id, content) => {
        const part = parts[id]
        return part ? (
          <Part part={part} isFirstOpen={id === openId} onPress={() => pressed(id)}>
            {content}
          </Part>
        ) : (
          content
        )
      }}
    />
  )
}

const pressed = (partId: string) => report({ type: 'storefront-press', partId })

/** The whole part can be pressed. The button does the same for a keyboard and a screen reader. */
function Part({
  part: { action, missing, isBlank, isOpen },
  isFirstOpen,
  onPress,
  children,
}: {
  part: EditablePart
  isFirstOpen: boolean
  onPress: () => void
  children: ReactNode
}) {
  const element = useRef<HTMLDivElement>(null)
  useEffect(() => {
    if (!isFirstOpen) return
    const show = () => bringIntoView(element.current!)
    show()
    // On a narrow screen the fields are open while the page is not in view, and has no height.
    let height = window.innerHeight
    const onResize = () => {
      if (height === 0) show()
      height = window.innerHeight
    }
    window.addEventListener('resize', onResize)
    return () => window.removeEventListener('resize', onResize)
  }, [isFirstOpen])

  return (
    <div ref={element} className="part" data-open={isOpen || undefined} onClick={onPress}>
      {isBlank ? (
        <div className="part-blank">
          <p>{missing}</p>
        </div>
      ) : (
        children
      )}
      {!isBlank && missing && <p className="part-missing">{missing}</p>}
      <button type="button" className="part-button">
        <Pencil aria-hidden className="size-4" />
        {action}
      </button>
    </div>
  )
}

/** `scrollIntoView` would also move the page around the frame. */
function bringIntoView(element: HTMLElement) {
  const { top, bottom } = element.getBoundingClientRect()
  if (top < window.innerHeight && bottom > 0 && (top >= 0 || bottom >= window.innerHeight)) return
  const isStill = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  window.scrollBy({ top: top - 16, behavior: isStill ? 'auto' : 'smooth' })
}

window.addEventListener('message', (event) => {
  const message = readMessage<FrameUpdate>(event, window.parent)
  if (message?.type !== 'storefront-page') return
  document.documentElement.style.setProperty('--scale', String(message.scale))
  const { page } = message
  root.render(
    page && ('campaign' in page ? <CampaignPreview {...page.campaign} /> : <LivePage {...page} />),
  )
})

// The browser can bring this page back from memory after the person has signed out.
window.addEventListener('pageshow', ({ persisted }) => {
  if (persisted) flushSync(() => root.render(null))
  report({ type: 'storefront-ready' })
})
