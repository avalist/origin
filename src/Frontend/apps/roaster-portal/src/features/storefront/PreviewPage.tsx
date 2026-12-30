import { LoadState } from '@origin/account'
import { Button, PageHeader, Panel } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router'
import { useLostAccess } from '../../shared/access'
import { blockNames, storefrontErrors } from './labels'
import { previewQuery, storefrontKey, type Preview } from './queries'

const widths = [
  // Never narrower than the point where the storefront changes to its wide layout.
  { name: 'จอคอมพิวเตอร์', className: 'w-full min-w-[64rem]' },
  { name: 'โทรศัพท์', className: 'mx-auto w-[390px]' },
] as const

/** The saved draft as consumers would see it. Only the brand can open it. */
export function PreviewPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [width, setWidth] = useState<(typeof widths)[number]>(widths[0])
  const query = useQuery(previewQuery)
  const view = useLostAccess(query.error, storefrontKey) ? undefined : query.data

  return (
    <div className="space-y-4">
      <title>ตัวอย่างหน้าร้าน | Coffee Collective</title>
      <PageHeader
        title="ตัวอย่างหน้าร้าน"
        headingRef={heading}
        back={
          <Link to="/storefront" className="underline underline-offset-4">
            หน้าร้าน
          </Link>
        }
        description="ฉบับร่าง ผู้บริโภคยังไม่เห็น"
        actions={
          view && (
            <div role="group" aria-label="ความกว้างของตัวอย่าง" className="flex gap-2">
              {widths.map((choice) => (
                <Button
                  key={choice.name}
                  variant={choice === width ? 'primary' : 'quiet'}
                  aria-pressed={choice === width}
                  onClick={() => setWidth(choice)}
                >
                  {choice.name}
                </Button>
              ))}
            </div>
          )
        }
      />
      <LoadState
        query={{ ...query, data: view }}
        loading="กำลังโหลดตัวอย่าง"
        texts={storefrontErrors}
      />
      {view && (
        <>
          <Omitted view={view} />
          {view.blocks.length === 0 && <p>ฉบับร่างยังไม่มีบล็อก ตัวอย่างจึงมีเฉพาะส่วนหัวของหน้าร้าน</p>}
          <div
            // It scrolls sideways on a narrow screen, and the storefront may hold nothing that takes focus.
            role="region"
            aria-label="ตัวอย่างหน้าร้าน"
            tabIndex={0}
            className="overflow-x-auto rounded-plate border bg-ivory-cream-floor"
          >
            <iframe
              // The frame reads the draft itself. It starts again when this page learns that something changed.
              key={JSON.stringify([view.version, view.omitted])}
              src="/storefront-frame.html"
              title="หน้าร้านฉบับร่าง"
              className={`block h-[max(32rem,calc(100dvh-10rem))] bg-background ${width.className}`}
            />
          </div>
        </>
      )}
    </div>
  )
}

const kinds: Record<string, { name: string; reason: string }> = {
  product: { name: 'สินค้า', reason: 'เพราะไม่มีผลอนุมัติที่ยังใช้ได้' },
  channel: { name: 'ช่องทาง', reason: 'เพราะไม่มีผลตรวจที่ยังใช้ได้' },
}

/** What the draft holds and the storefront cannot show now. */
function Omitted({ view: { blocks, omitted } }: { view: Preview }) {
  if (omitted.length === 0) return null
  return (
    <Panel title="รายการที่ไม่แสดงในหน้าร้าน">
      <ul className="list-disc space-y-1 pl-5">
        {blocks.flatMap((block, index) => {
          const items = omitted.filter(({ blockId }) => blockId === block.id)
          const [first] = items
          if (!first) return []
          const kind = kinds[first.kind] ?? { name: first.kind, reason: '' }
          return (
            <li key={block.id}>
              บล็อกที่ {index + 1} {blockNames[block.type] ?? block.type}
              {block.heading && ` “${block.heading}”`}: {kind.name} {items.length} รายการ{' '}
              {kind.reason}
            </li>
          )
        })}
      </ul>
      <p className="mt-2 text-muted-foreground">
        รายการเหล่านี้ยังอยู่ในฉบับร่าง และต้องนำออกหรือได้รับอนุมัติใหม่ก่อนจึงจะเผยแพร่ได้
      </p>
    </Panel>
  )
}
