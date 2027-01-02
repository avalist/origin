import { LoadState } from '@origin/account'
import type { components } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Status, Table } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useInfiniteQuery, useQuery, useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { Fragment, useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router'
import { api } from '../../shared/api'
import { enforcementQuery } from '../../shared/enforcement'
import type { UpdateActionForm } from '../../shared/form-part'
import { isLost } from '../../shared/is-lost'
import { formatTime } from '../../shared/time'

type Update = components['schemas']['UpdateResponse']

const columns = ['เผยแพร่เมื่อ', 'ข่าว', 'สินค้า', '']

/** What a brand wrote for its followers, and the way to act on one of them. */
export function UpdatesPage({ RecordForm }: { RecordForm: UpdateActionForm }) {
  const { id = '' } = useParams()
  return <Updates key={id} brandId={id} RecordForm={RecordForm} />
}

function Updates({ brandId, RecordForm }: { brandId: string; RecordForm: UpdateActionForm }) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const focusTop = () => heading.current?.focus()
  useEffect(focusTop, [])
  const [notice, setNotice] = useState('')
  const form = useOpenForm<string>(focusTop)
  const queryKey = ['updates', brandId]
  const query = useInfiniteQuery({
    queryKey,
    queryFn: ({ signal, pageParam }) =>
      api.get('/api/v1/admin/brands/{id}/updates', {
        path: { id: brandId },
        query: { before: pageParam },
        signal,
      }),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.next ?? undefined,
  })
  const enforcement = useQuery(enforcementQuery(brandId))
  const actions = enforcement.data
  const items = isLost(query.error) ? undefined : query.data?.pages.flatMap((page) => page.items)

  return (
    <div className="space-y-4">
      <title>ข่าวจากร้าน | Coffee Collective</title>
      <PageHeader
        title="ข่าวจากร้าน"
        headingRef={heading}
        notice={notice}
        description="ข่าวที่แบรนด์เขียนถึงผู้ติดตาม แสดงทันทีโดยไม่มีการตรวจสอบก่อน ดูและยกเลิกมาตรการได้ที่หน้าแบรนด์"
        back={
          <Link to={`/brands/${brandId}`} className="underline underline-offset-4">
            แบรนด์
          </Link>
        }
      />
      <LoadState query={{ ...query, data: items }} loading="กำลังโหลดข่าว" />
      {enforcement.error && <LoadState query={enforcement} loading="กำลังโหลดมาตรการ" />}
      {items && (
        <div className="overflow-clip rounded-plate border">
          {items.length === 0 ? (
            <p className="p-4">แบรนด์นี้ยังไม่มีข่าว</p>
          ) : (
            <Table label="ข่าวจากร้าน" columns={columns}>
              <Table.Body>
                {items.map((update) => (
                  <Fragment key={update.id}>
                    <UpdateRow
                      update={update}
                      onAct={
                        actions && form.editing !== update.id
                          ? () => {
                              setNotice('')
                              form.open(update.id)
                            }
                          : undefined
                      }
                    />
                    {actions && form.editing === update.id && (
                      <Table.Extra columns={columns.length}>
                        <RecordForm
                          brandId={brandId}
                          updateId={update.id}
                          actions={actions.filter(({ updateId }) => updateId === update.id)}
                          onUnsaved={form.setIsUnsaved}
                          onSaved={(message) => {
                            void client.invalidateQueries({ queryKey })
                            form.close()
                            setNotice(message)
                            focusTop()
                          }}
                          onCancel={() => form.open()}
                          focusTop={focusTop}
                        />
                      </Table.Extra>
                    )}
                  </Fragment>
                ))}
              </Table.Body>
            </Table>
          )}
        </div>
      )}
      {items && query.hasNextPage && (
        <Button
          variant="quiet"
          size="small"
          loading={query.isFetchingNextPage}
          onClick={() => void query.fetchNextPage()}
        >
          แสดงเพิ่ม
        </Button>
      )}
      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกในมาตรการจะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

function UpdateRow({
  update: { text, productId, productTitle, publishedAt, editedAt, isHidden },
  onAct,
}: {
  update: Update
  /** Nothing while the form is open, or while the actions are not known. */
  onAct?: () => void
}) {
  const time = formatTime(publishedAt)
  return (
    <Table.Row>
      <Table.Head>
        {time}
        {editedAt && (
          <span className="block text-sm font-normal text-muted-foreground">
            แก้ไขแล้ว {formatTime(editedAt)}
          </span>
        )}
      </Table.Head>
      <Table.Cell wide>
        {isHidden && (
          <span className="mb-1 block">
            <Status tone="stop">ถูกซ่อน</Status>
          </span>
        )}
        <span className="block wrap-anywhere whitespace-pre-line">{text}</span>
      </Table.Cell>
      <Table.Cell>
        {productId ? (
          <span className="wrap-anywhere">{productTitle ?? 'ไม่ได้เผยแพร่อยู่ตอนนี้'}</span>
        ) : (
          <span className="text-muted-foreground">ไม่ระบุ</span>
        )}
      </Table.Cell>
      <Table.Cell>
        {onAct && (
          <Button variant="quiet" size="small" aria-label={`เพิ่มมาตรการ – ${time}`} onClick={onAct}>
            <Plus />
            เพิ่มมาตรการ
          </Button>
        )}
      </Table.Cell>
    </Table.Row>
  )
}
