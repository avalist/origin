import { Button } from '@origin/ui'
import { useQueryClient, type QueryKey } from '@tanstack/react-query'
import { useEffect, useEffectEvent, useLayoutEffect, useRef, useState } from 'react'
import {
  readMessage,
  sendMessage,
  type CampaignFramePage,
  type FramePage,
  type FrameReport,
} from './frame-messages'

/** Wide enough for the wide layout of the storefront. */
const desktopWidth = 1180
const phoneWidth = 390

/**
 * The storefront or a campaign as customers will see it, in a page of its own so that the styles of the portal do not reach it. It
 * fills the element around it, and is drawn smaller where there is less room than the chosen screen has. Without a
 * `page` it is empty.
 */
export function StorefrontFrame({
  title,
  page,
  queryKey,
  device,
  onPress,
}: {
  title: string
  page: FramePage | CampaignFramePage | undefined
  /** What the page comes from. It is read again when the browser brings the portal back from memory. */
  queryKey: QueryKey
  device: 'desktop' | 'phone'
  /** Someone pressed this part, which is a block ID or `headerPart`. */
  onPress?: (partId: string) => void
}) {
  const client = useQueryClient()
  const box = useRef<HTMLDivElement>(null)
  const frame = useRef<HTMLIFrameElement>(null)
  const [room, setRoom] = useState(0)
  /** After the browser brought the portal back from memory, the person may no longer be signed in. */
  const [restored, setRestored] = useState<'checking' | 'failed'>()

  useLayoutEffect(() => {
    const element = box.current!
    const measure = () => setRoom(element.clientWidth)
    measure()
    const observer = new ResizeObserver(measure)
    observer.observe(element)
    return () => observer.disconnect()
  }, [])
  const width = device === 'phone' ? phoneWidth : Math.max(desktopWidth, room)
  const scale = room ? Math.min(1, room / width) : 1

  const send = () => {
    const target = frame.current?.contentWindow
    if (target)
      sendMessage(target, {
        type: 'storefront-page',
        page: (!restored && page) || null,
        scale,
      })
  }
  const answer = useEffectEvent((event: MessageEvent<unknown>) => {
    const message = readMessage<FrameReport>(event, frame.current?.contentWindow)
    if (message?.type === 'storefront-ready') send()
    else if (message?.type === 'storefront-press') onPress?.(message.partId)
  })
  const sendChanges = useEffectEvent(send)
  useEffect(() => sendChanges(), [page, scale, restored])

  const check = async () => {
    setRestored('checking')
    try {
      await client.refetchQueries({ queryKey, type: 'active' }, { throwOnError: true })
      setRestored(undefined)
    } catch {
      setRestored('failed')
    }
  }
  const checkAfterRestore = useEffectEvent(({ persisted }: PageTransitionEvent) => {
    if (persisted) void check()
  })
  useEffect(() => {
    const onMessage = (event: MessageEvent<unknown>) => answer(event)
    const onShow = (event: PageTransitionEvent) => checkAfterRestore(event)
    window.addEventListener('message', onMessage)
    window.addEventListener('pageshow', onShow)
    return () => {
      window.removeEventListener('message', onMessage)
      window.removeEventListener('pageshow', onShow)
    }
  }, [])

  return (
    <div ref={box} className="relative size-full overflow-clip">
      <iframe
        ref={frame}
        src="/storefront-frame.html"
        title={title}
        className="absolute top-0 left-1/2 origin-top bg-background"
        style={{ width, height: `${100 / scale}%`, transform: `translateX(-50%) scale(${scale})` }}
      />
      {restored === 'failed' && (
        <div role="alert" className="relative space-y-3 p-5">
          <p>เปิด{title}ไม่ได้</p>
          <Button variant="quiet" onClick={() => void check()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
    </div>
  )
}
