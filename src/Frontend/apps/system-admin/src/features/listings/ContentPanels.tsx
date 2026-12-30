import { Facts, Panel, Status, Table } from '@origin/ui'
import type { ReactNode } from 'react'
import { Changed } from '../../shared/Changed'
import { formatTime } from '../../shared/time'
import { attributesOf, availabilityState } from './labels'
import { Picture } from './Picture'
import type { Content, ListingId, Reviewed } from './queries'

/** Terms have the label that they had when the version was submitted. */
const labelOf = ({ terms }: Content, id: string | null) =>
  terms.find((term) => term.id === id)?.label ?? '–'
const labelsOf = ({ terms }: Content, field: string) =>
  terms
    .filter((term) => term.field === field)
    .map(({ label }) => label)
    .join(', ')

type Read = (content: Content) => string | null

/** Everything that the brand wrote. What differs from the approved version is marked, with what it was. */
function ComparedFacts({
  content,
  approved,
  items,
}: {
  content: Content
  approved?: Content
  items: [name: string, read: Read][]
}) {
  return (
    <Facts
      items={items.map(([name, read]): [string, ReactNode] => {
        const text = (from: Content) => read(from) || 'ไม่ได้กรอก'
        return [
          name,
          <Compared key={name} now={text(content)} before={approved && text(approved)} />,
        ]
      })}
    />
  )
}

function Compared({
  now,
  before,
  children = now,
}: {
  now: string
  before?: string
  children?: ReactNode
}) {
  const value = <span className="whitespace-pre-line">{children}</span>
  return before === undefined || before === now ? value : <Changed before={before}>{value}</Changed>
}

export const DetailFacts = ({ content, approved }: { content: Content; approved?: Content }) => (
  <ComparedFacts
    content={content}
    approved={approved}
    items={[
      ['ชื่อสินค้า', ({ title }) => title],
      ['ชื่อแบรนด์', ({ brandName }) => brandName],
      ['รายละเอียด', ({ description }) => description],
      ...attributesOf(content.category).map(({ field, name }): [string, Read] => [
        name,
        (from) => labelsOf(from, field),
      ]),
      ...(content.category === 'craft_chocolate'
        ? [
            [
              'เปอร์เซ็นต์โกโก้',
              ({ attributes }) => `${attributes.cacaoPercentage ?? '–'}%`,
            ] satisfies [string, Read],
          ]
        : []),
      ['คำกล่าวอ้างเกี่ยวกับสินค้า', ({ claims }) => claims],
    ]}
  />
)

export const TastePanel = ({ content, approved }: { content: Content; approved?: Content }) => (
  <Panel flush title="รสชาติ">
    <ComparedFacts
      content={content}
      approved={approved}
      items={[
        ['รส', (from) => labelsOf(from, 'taste')],
        ['รสหลัก', (from) => labelOf(from, from.primaryTaste)],
        ['แท็กกลิ่นรส', (from) => labelsOf(from, 'tag')],
        ['คำบอกรสเพิ่มเติม', ({ notes }) => notes],
      ]}
    />
  </Panel>
)

const variantTexts = (content: Content, variant: Content['variants'][number]) => ({
  grams: `${variant.grams.toLocaleString('en-US')} กรัม`,
  format: labelOf(content, variant.format),
  grind: labelOf(content, variant.grind),
  price: `${variant.priceThb} บาท`,
  availability: availabilityState(variant.availability).name,
})

/** A variant keeps its ID from version to version, so each is compared with itself. */
export function VariantsPanel({ content, approved }: { content: Content; approved?: Content }) {
  const removed = approved?.variants.filter(
    (old) => !content.variants.some(({ id }) => id === old.id),
  )
  return (
    <Panel flush title="ขนาดและราคา">
      <Table label="ขนาดและราคา" columns={['น้ำหนัก', 'รูปแบบ', 'ระดับการบด', 'ราคา', 'สถานะขาย']}>
        <Table.Body>
          {content.variants.map((variant) => {
            const old = approved?.variants.find(({ id }) => id === variant.id)
            const now = variantTexts(content, variant)
            const before = approved && old && variantTexts(approved, old)
            return (
              <Table.Row key={variant.id}>
                <Table.Head>
                  <Compared now={now.grams} before={before?.grams} />
                  {approved && !old && (
                    <span className="block">
                      <Status tone="wait">เพิ่มใหม่</Status>
                    </span>
                  )}
                </Table.Head>
                <Table.Cell>
                  <Compared now={now.format} before={before?.format} />
                </Table.Cell>
                <Table.Cell>
                  <Compared now={now.grind} before={before?.grind} />
                </Table.Cell>
                <Table.Cell>
                  <Compared now={now.price} before={before?.price} />
                </Table.Cell>
                <Table.Cell>
                  <Compared now={now.availability} before={before?.availability}>
                    <Status tone={availabilityState(variant.availability).tone}>
                      {now.availability}
                    </Status>
                  </Compared>
                </Table.Cell>
              </Table.Row>
            )
          })}
        </Table.Body>
      </Table>
      {approved && !!removed?.length && (
        <div className="border-t px-4 py-3">
          <p className="font-medium">ขนาดที่นำออกจากฉบับที่อนุมัติไว้</p>
          <ul>
            {removed.map((variant) => (
              <li key={variant.id} className="wrap-anywhere">
                {Object.values(variantTexts(approved, variant)).join(' · ')}
              </li>
            ))}
          </ul>
        </div>
      )}
    </Panel>
  )
}

/** The confirmed right to use each image is the only evidence that a version has. */
export function ImagesPanel({
  listing,
  reviewed: { content, imageRights },
  approved,
}: {
  listing: ListingId
  reviewed: Reviewed
  approved?: Content
}) {
  const { imageIds, coverImageId, revision } = content
  const removed = approved?.imageIds.filter((id) => !imageIds.includes(id))
  // Only the images of both versions can have changed places.
  const isReordered =
    !!approved &&
    imageIds.filter((id) => approved.imageIds.includes(id)).join() !==
      approved.imageIds.filter((id) => imageIds.includes(id)).join()
  return (
    <Panel title="รูปภาพ">
      {isReordered && (
        <p>
          <Status tone="wait">เปลี่ยน</Status> ลำดับภาพต่างจากฉบับที่อนุมัติไว้
        </p>
      )}
      <ul aria-label="รูปภาพของฉบับนี้" className="space-y-4">
        {imageIds.map((imageId, index) => {
          const name = `ภาพที่ ${index + 1}`
          const rights = imageRights.find((row) => row.imageId === imageId)
          return (
            <li key={imageId} className="flex flex-wrap gap-4">
              <Picture listing={listing} revisionId={revision.id} imageId={imageId} name={name} />
              <div className="min-w-0 flex-1 basis-52 space-y-1 wrap-anywhere">
                <p className="flex flex-wrap items-center gap-x-3 gap-y-1">
                  <span className="font-medium">
                    {name}
                    {imageId === coverImageId && ' (ภาพปก)'}
                  </span>
                  {approved && !approved.imageIds.includes(imageId) && (
                    <Status tone="wait">เพิ่มใหม่</Status>
                  )}
                  {approved && imageId === coverImageId && approved.coverImageId !== imageId && (
                    <Status tone="wait">เปลี่ยนภาพปก</Status>
                  )}
                </p>
                <p className="text-sm text-muted-foreground">
                  {rights
                    ? `ยืนยันสิทธิ์ใช้ภาพเมื่อ ${formatTime(rights.confirmedAt)} โดยบัญชี ${rights.confirmedBy}`
                    : 'ไม่พบการยืนยันสิทธิ์ใช้ภาพ'}
                </p>
              </div>
            </li>
          )
        })}
      </ul>
      {approved && !!removed?.length && (
        <div className="space-y-2 border-t pt-3">
          <p className="font-medium">ภาพที่นำออกจากฉบับที่อนุมัติไว้</p>
          <ul aria-label="ภาพที่นำออก" className="flex flex-wrap gap-4">
            {removed.map((imageId, index) => (
              <li key={imageId}>
                <Picture
                  listing={listing}
                  revisionId={approved.revision.id}
                  imageId={imageId}
                  name={`ภาพที่นำออก ${index + 1}`}
                />
              </li>
            ))}
          </ul>
        </div>
      )}
    </Panel>
  )
}
