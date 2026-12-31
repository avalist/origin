import { Facts, Panel, Status, Table } from '@origin/ui'
import type { ReactNode } from 'react'
import { Changed } from '../../shared/Changed'
import { formatTime } from '../../shared/time'
import { attributesOf, availabilityState } from './labels'
import { Picture } from './Picture'
import type { Content, ListingId, Reviewed } from './queries'

/** Terms have the label that they had when the version was published. */
const labelOf = ({ terms }: Content, id: string | null) =>
  terms.find((term) => term.id === id)?.label ?? '–'
const labelsOf = ({ terms }: Content, field: string) =>
  terms
    .filter((term) => term.field === field)
    .map(({ label }) => label)
    .join(', ')

type Read = (content: Content) => string | null

/** Everything that the brand wrote. What differs from the version that passed is marked, with what it was. */
function ComparedFacts({
  content,
  passed,
  items,
}: {
  content: Content
  passed?: Content
  items: [name: string, read: Read][]
}) {
  return (
    <Facts
      items={items.map(([name, read]): [string, ReactNode] => {
        const text = (from: Content) => read(from) || 'ไม่ได้กรอก'
        return [name, <Compared key={name} now={text(content)} before={passed && text(passed)} />]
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
  return before === undefined || before === now ? (
    value
  ) : (
    <Changed before={before} beforeName="ในฉบับที่ผ่านแล้ว">
      {value}
    </Changed>
  )
}

export const DetailFacts = ({ content, passed }: { content: Content; passed?: Content }) => (
  <ComparedFacts
    content={content}
    passed={passed}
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

export const TastePanel = ({ content, passed }: { content: Content; passed?: Content }) => (
  <Panel flush title="รสชาติ">
    <ComparedFacts
      content={content}
      passed={passed}
      items={[
        ['รส', (from) => labelsOf(from, 'taste')],
        ['รสหลัก', (from) => labelOf(from, from.primaryTaste)],
        ['แท็กกลิ่นรส', (from) => labelsOf(from, 'tag')],
        ['คำบอกรสเพิ่มเติม', ({ notes }) => notes],
      ]}
    />
  </Panel>
)

/** What the brand changed at once after publishing this version. It counts while the version is published. */
const Live = ({ now, published }: { now: string; published: string }) =>
  now !== published && <span className="block font-medium">แบรนด์เปลี่ยนภายหลังเป็น: {now}</span>

const variantTexts = (content: Content, variant: Content['variants'][number]) => ({
  grams: `${variant.grams.toLocaleString('en-US')} กรัม`,
  format: labelOf(content, variant.format),
  grind: labelOf(content, variant.grind),
  price: `${variant.priceThb} บาท`,
  availability: availabilityState(variant.availability).name,
})

/** A variant keeps its ID from version to version, so each is compared with itself. */
export function VariantsPanel({ content, passed }: { content: Content; passed?: Content }) {
  const removed = passed?.variants.filter(
    (old) => !content.variants.some(({ id }) => id === old.id),
  )
  return (
    <Panel flush title="ขนาดและราคา">
      <Table label="ขนาดและราคา" columns={['น้ำหนัก', 'รูปแบบ', 'ระดับการบด', 'ราคา', 'สถานะขาย']}>
        <Table.Body>
          {content.variants.map((variant) => {
            const old = passed?.variants.find(({ id }) => id === variant.id)
            const now = variantTexts(content, variant)
            const before = passed && old && variantTexts(passed, old)
            return (
              <Table.Row key={variant.id}>
                <Table.Head>
                  <Compared now={now.grams} before={before?.grams} />
                  {passed && !old && (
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
                  <Live now={`${variant.livePriceThb} บาท`} published={now.price} />
                </Table.Cell>
                <Table.Cell>
                  <Compared now={now.availability} before={before?.availability}>
                    <Status tone={availabilityState(variant.availability).tone}>
                      {now.availability}
                    </Status>
                  </Compared>
                  <Live
                    now={availabilityState(variant.liveAvailability).name}
                    published={now.availability}
                  />
                </Table.Cell>
              </Table.Row>
            )
          })}
        </Table.Body>
      </Table>
      {passed && !!removed?.length && (
        <div className="border-t px-4 py-3">
          <p className="font-medium">ขนาดที่นำออกจากฉบับที่ผ่านแล้ว</p>
          <ul>
            {removed.map((variant) => (
              <li key={variant.id} className="wrap-anywhere">
                {Object.values(variantTexts(passed, variant)).join(' · ')}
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
  passed,
}: {
  listing: ListingId
  reviewed: Reviewed
  passed?: Content
}) {
  const { imageIds, coverImageId, revision } = content
  const removed = passed?.imageIds.filter((id) => !imageIds.includes(id))
  // Only the images of both versions can have changed places.
  const isReordered =
    !!passed &&
    imageIds.filter((id) => passed.imageIds.includes(id)).join() !==
      passed.imageIds.filter((id) => imageIds.includes(id)).join()
  return (
    <Panel title="รูปภาพ">
      {isReordered && (
        <p>
          <Status tone="wait">เปลี่ยน</Status> ลำดับภาพต่างจากฉบับที่ผ่านแล้ว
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
                  {passed && !passed.imageIds.includes(imageId) && (
                    <Status tone="wait">เพิ่มใหม่</Status>
                  )}
                  {passed && imageId === coverImageId && passed.coverImageId !== imageId && (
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
      {passed && !!removed?.length && (
        <div className="space-y-2 border-t pt-3">
          <p className="font-medium">ภาพที่นำออกจากฉบับที่ผ่านแล้ว</p>
          <ul aria-label="ภาพที่นำออก" className="flex flex-wrap gap-4">
            {removed.map((imageId, index) => (
              <li key={imageId}>
                <Picture
                  listing={listing}
                  revisionId={passed.revision.id}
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
