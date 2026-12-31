import { LoadState } from '@origin/account'
import type { components } from '@origin/api-client'
import { Facts, PageHeader, Panel, Status } from '@origin/ui'
import { Storefront } from '@origin/storefront-view'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { Link, useParams } from 'react-router'
import { api } from '../../shared/api'
import { enforcementQuery, isActive } from '../../shared/enforcement'
import { formatTime } from '../../shared/time'

type Published = components['schemas']['PublishedStorefrontResponse']

const errors = {
  storefront_not_published: 'แบรนด์นี้ยังไม่มีหน้าร้านที่เผยแพร่',
  storefront_content_invalid: 'หน้าร้านที่เก็บไว้ไม่ตรงกับที่บันทึก จึงเปิดไม่ได้',
}

/** The published storefront of a brand, for reading, also while an action hides it. */
export function StorefrontPage() {
  const { id = '' } = useParams()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const query = useQuery({
    queryKey: ['published-storefront', id],
    queryFn: ({ signal }) =>
      api.get('/api/v1/admin/brands/{id}/storefront', { path: { id }, signal }),
  })
  const storefront = query.data
  const title = storefront ? `หน้าร้าน ${storefront.publicName}` : 'หน้าร้านที่เผยแพร่'

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        description="ดูอย่างเดียว ลูกค้ายังไม่เห็นหน้านี้"
        back={
          <Link to={`/brands/${id}`} className="underline underline-offset-4">
            แบรนด์
          </Link>
        }
      />
      <LoadState query={query} loading="กำลังโหลดหน้าร้าน" texts={errors} />
      {storefront && (
        <>
          <Panel flush title="ฉบับที่เผยแพร่">
            <PublishedFacts brandId={id} storefront={storefront} />
          </Panel>
          <Frame title={title}>
            <Storefront
              // No route gives an operator the cover of a product by its ID.
              view={{
                ...storefront,
                blocks: storefront.blocks.map((block) => ({
                  ...block,
                  products:
                    block.products?.map((product) => ({ ...product, hasCover: false })) ?? null,
                })),
              }}
              imageUrl={(imageId) => `/api/v1/admin/brands/${id}/storefront/images/${imageId}`}
              coverUrl={() => ''}
            />
          </Frame>
        </>
      )}
    </div>
  )
}

function PublishedFacts({
  brandId,
  storefront: { version, acknowledgedAt, omitted },
}: {
  brandId: string
  storefront: Published
}) {
  const enforcement = useQuery(enforcementQuery(brandId))
  const isHidden = enforcement.data?.some(
    (action) => isActive(action) && action.target !== 'product',
  )
  const items: [string, ReactNode][] = [
    ['ฉบับ', `ฉบับที่ ${version} เผยแพร่เมื่อ ${formatTime(acknowledgedAt)}`],
    [
      'มาตรการ',
      enforcement.data ? (
        isHidden ? (
          <Status key="hidden" tone="stop">
            ถูกซ่อนด้วยมาตรการ
          </Status>
        ) : (
          'ไม่มีมาตรการที่ซ่อนหน้าร้าน'
        )
      ) : enforcement.isError ? (
        'โหลดมาตรการไม่ได้ ดูที่หน้าแบรนด์'
      ) : (
        'กำลังโหลด'
      ),
    ],
    ['ภาพสินค้า', 'ไม่แสดงในหน้านี้ ดูได้ที่หน้าตรวจสอบของแต่ละสินค้า'],
    ...(omitted.length > 0
      ? [
          ['ไม่ได้แสดง', `สินค้าหรือช่องทาง ${omitted.length} รายการในหน้าร้านนี้แสดงไม่ได้ในตอนนี้`] satisfies [
            string,
            ReactNode,
          ],
        ]
      : []),
  ]
  return <Facts items={items} />
}

/** A page of its own, so that the storefront gets its own styles and width instead of those of the portal. */
function Frame({ title, children }: { title: string; children: ReactNode }) {
  const [root, setRoot] = useState<HTMLElement | null>()
  return (
    <>
      <iframe
        src="/storefront-frame.html"
        title={title}
        className="block h-[80dvh] w-full rounded-plate border bg-background"
        onLoad={({ currentTarget }) =>
          setRoot(currentTarget.contentDocument?.getElementById('root'))
        }
      />
      {root && createPortal(children, root)}
    </>
  )
}
