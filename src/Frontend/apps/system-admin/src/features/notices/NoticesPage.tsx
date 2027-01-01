import { ErrorAlert, LoadState } from '@origin/account'
import { Button, buttonVariants, PageHeader, Panel } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/time'
import { noticesKey, useNotices, type Notice } from './queries'

/** Which notice is open is kept in the address, so that a reload or a link opens the same one. */
export function NoticesPage() {
  const notices = useNotices()
  const [params, setParams] = useSearchParams()
  const [message, setMessage] = useState('')
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])

  const items = notices.data?.pages.flatMap((page) => page.items)
  const selected = items?.find(({ id }) => id === params.get('notice'))
  const groups = [
    { name: 'ยังไม่ได้อ่าน', items: items?.filter(({ readAt }) => !readAt) ?? [] },
    { name: 'อ่านแล้ว', items: items?.filter(({ readAt }) => readAt) ?? [] },
  ].filter((group) => group.items.length > 0)

  return (
    <div className="space-y-4">
      <title>การแจ้งเตือน | Coffee Collective</title>
      <PageHeader title="การแจ้งเตือน" headingRef={heading} notice={message} />
      <LoadState query={notices} loading="กำลังโหลดการแจ้งเตือน" />
      {items?.length === 0 && <p>ยังไม่มีการแจ้งเตือน</p>}
      {items && items.length > 0 && (
        <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,22rem)_minmax(0,44rem)]">
          <div className="space-y-3">
            {groups.map((group) => (
              <Panel key={group.name} flush title={group.name}>
                <ul>
                  {group.items.map((notice) => (
                    <li key={notice.id} className="border-t">
                      <button
                        type="button"
                        aria-current={notice === selected || undefined}
                        onClick={() => {
                          setMessage('')
                          setParams({ notice: notice.id }, { replace: true })
                        }}
                        className="block w-full px-4 py-2.5 text-left hover:bg-card/60 aria-[current=true]:bg-card"
                      >
                        <span
                          className={`block break-words ${notice.readAt ? '' : 'font-semibold'}`}
                        >
                          {notice.title}
                        </span>
                        <time
                          dateTime={notice.occurredAt}
                          className="block text-sm text-muted-foreground"
                        >
                          {formatTime(notice.occurredAt)}
                        </time>
                      </button>
                    </li>
                  ))}
                </ul>
              </Panel>
            ))}
            {notices.hasNextPage && (
              <Button
                variant="quiet"
                size="small"
                loading={notices.isFetchingNextPage}
                onClick={() => void notices.fetchNextPage()}
              >
                ดูการแจ้งเตือนก่อนหน้า
              </Button>
            )}
          </div>
          {selected ? (
            <NoticeText
              key={selected.id}
              notice={selected}
              onRead={() => {
                setMessage('ทำเครื่องหมายว่าอ่านแล้ว')
                heading.current?.focus()
              }}
            />
          ) : (
            <p className="text-muted-foreground max-lg:hidden lg:pt-3">เลือกการแจ้งเตือนเพื่ออ่าน</p>
          )}
        </div>
      )}
    </div>
  )
}

function NoticeText({ notice, onRead }: { notice: Notice; onRead: () => void }) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const read = useMutation({
    mutationFn: () => api.post('/api/v1/admin/notices/{id}/read', { path: { id: notice.id } }),
    onSettled: () => client.invalidateQueries({ queryKey: noticesKey }),
    onSuccess: onRead,
  })
  const link = linkOf(notice)
  return (
    <Panel title={notice.title} headingRef={heading} className="lg:sticky lg:top-5">
      <p className="text-sm text-muted-foreground">
        <time dateTime={notice.occurredAt}>{formatTime(notice.occurredAt)}</time>
        {notice.readAt && ` · อ่านเมื่อ ${formatTime(notice.readAt)}`}
      </p>
      {/* A blank line separates paragraphs. */}
      {notice.body.split('\n\n').map((paragraph, index) => (
        <p key={index} className="max-w-prose break-words">
          {paragraph}
        </p>
      ))}
      <ErrorAlert error={read.error} />
      <div className="flex flex-wrap gap-2">
        {link && (
          <Link to={link.to} className={buttonVariants()}>
            {link.name}
          </Link>
        )}
        {!notice.readAt && (
          <Button variant="quiet" loading={read.isPending} onClick={() => read.mutate()}>
            ทำเครื่องหมายว่าอ่านแล้ว
          </Button>
        )}
      </div>
    </Panel>
  )
}

/**
 * Where the operator acts on it. A campaign notice does not say which campaign, so it leads to those that wait, or to
 * those that need another approval.
 */
function linkOf({ activity, template, brandId, productId }: Notice) {
  if (!brandId) return undefined
  if (template === 'campaign_outdated')
    return { to: '/campaigns?filter=outdated', name: 'เปิดรายการแคมเปญ' }
  if (activity === 'campaigns') return { to: '/campaigns', name: 'เปิดรายการแคมเปญ' }
  return productId
    ? { to: `/listings/${brandId}/${productId}`, name: 'เปิดหน้าตรวจสอบสินค้า' }
    : { to: `/brands/${brandId}/verification`, name: 'เปิดหน้าตรวจสอบแบรนด์' }
}
