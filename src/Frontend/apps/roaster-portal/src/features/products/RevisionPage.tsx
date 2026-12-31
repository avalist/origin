import { LoadState } from '@origin/account'
import { Facts, PageHeader, Panel, Status, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { categoryName } from '../../shared/labels'
import {
  attributesOf,
  availabilityState,
  hasCacaoPercentage,
  listingState,
  productErrors,
  sectionNames,
} from './labels'
import { Picture } from './Picture'
import { revisionQuery, useLostProducts, type RevisionContent } from './queries'
import { revisionFacts } from './revision-facts'

/** One version, for reading. It stays as it was, whatever happens to the draft. */
export function RevisionPage() {
  const { id = '', revisionId = '' } = useParams()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [id, revisionId])
  const query = useQuery(revisionQuery(id, revisionId))
  const content = useLostProducts(query.error) ? undefined : query.data
  const title = content ? `${content.title} – ฉบับที่ ${content.revision.number}` : 'ฉบับของสินค้า'

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        back={
          <Link to={`/products/${id}`} className="underline underline-offset-4">
            แบบร่างสินค้า
          </Link>
        }
        description={content && `${categoryName(content.category)} · ข้อมูลตามที่ส่งเผยแพร่ แก้ไขไม่ได้`}
      />
      <InactiveNotice />
      <LoadState query={{ ...query, data: content }} loading="กำลังโหลดฉบับนี้" texts={productErrors} />
      {content && <Content productId={id} content={content} />}
    </div>
  )
}

function Content({ productId, content }: { productId: string; content: RevisionContent }) {
  const { revision, category, attributes, terms, variants } = content
  const state = listingState(revision.status)
  const labels = new Map(terms.map((term) => [term.id, term.label]))
  const label = (id: string | null | undefined) => (id && labels.get(id)) || '–'
  const labelsOf = (field: string) =>
    terms
      .filter((term) => term.field === field)
      .map((term) => term.label)
      .join(', ')

  const details: [string, ReactNode][] = [
    ['ชื่อสินค้า', content.title],
    ['ชื่อแบรนด์', content.brandName],
    ['รายละเอียด', <Lines key="description" text={content.description} />],
    ...attributesOf(category).map(({ key, name }): [string, ReactNode] => [
      name,
      label(attributes[key]),
    ]),
  ]
  if (hasCacaoPercentage(category))
    details.push(['เปอร์เซ็นต์โกโก้', `${attributes.cacaoPercentage ?? '–'}%`])
  details.push(['คำกล่าวอ้างเกี่ยวกับสินค้า', <Lines key="claims" text={content.claims} />])

  return (
    <div className="max-w-[60rem] space-y-4">
      <Panel flush title="สถานะของฉบับนี้" aside={<Status tone={state.tone}>{state.name}</Status>}>
        <Facts items={revisionFacts(revision)} />
      </Panel>
      <Panel flush title={sectionNames.details}>
        <Facts items={details} />
      </Panel>
      <Panel flush title={sectionNames.variants}>
        <Table
          label={sectionNames.variants}
          columns={['น้ำหนัก', 'รูปแบบ', 'ระดับการบด', 'ราคา', 'สถานะขาย']}
        >
          <Table.Body>
            {variants.map((variant) => {
              const availability = availabilityState(variant.availability)
              return (
                <Table.Row key={variant.id}>
                  <Table.Head>{variant.grams.toLocaleString('en-US')} กรัม</Table.Head>
                  <Table.Cell>{label(variant.format)}</Table.Cell>
                  <Table.Cell>{label(variant.grind)}</Table.Cell>
                  <Table.Cell>{variant.priceThb} บาท</Table.Cell>
                  <Table.Cell>
                    <Status tone={availability.tone}>{availability.name}</Status>
                  </Table.Cell>
                </Table.Row>
              )
            })}
          </Table.Body>
        </Table>
      </Panel>
      <Panel flush title={sectionNames.taste}>
        <Facts
          items={[
            ['รส', labelsOf('taste')],
            ['รสหลัก', label(content.primaryTaste)],
            ['แท็กกลิ่นรส', labelsOf('tag') || <Lines key="tags" text={null} />],
            ['คำบอกรสเพิ่มเติม', <Lines key="notes" text={content.notes} />],
          ]}
        />
      </Panel>
      <Panel title={sectionNames.images}>
        <ul aria-label="รูปภาพของฉบับนี้" className="flex flex-wrap gap-4">
          {content.imageIds.map((imageId, index) => {
            const name = `ภาพที่ ${index + 1}`
            return (
              <li key={imageId} className="space-y-1">
                <Picture
                  productId={productId}
                  revisionId={revision.id}
                  imageId={imageId}
                  name={name}
                  size="size-40"
                />
                <p>
                  {name}
                  {imageId === content.coverImageId && ' (ภาพปก)'}
                </p>
              </li>
            )
          })}
        </ul>
      </Panel>
    </div>
  )
}

/** Text as it was typed, or that an optional one was left out. */
const Lines = ({ text }: { text: string | null }) =>
  text ? (
    <span className="whitespace-pre-line">{text}</span>
  ) : (
    <span className="text-muted-foreground">ไม่ได้กรอก</span>
  )
