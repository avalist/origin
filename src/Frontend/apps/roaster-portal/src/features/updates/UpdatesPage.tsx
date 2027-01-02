import { ErrorAlert, LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Status, Table } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { useLostAccess } from '../../shared/access'
import { api } from '../../shared/api'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { formatTime } from '../../shared/labels'
import { addressRequired, dailyLimit, updateErrors } from './labels'
import { addressQuery, productsQuery, updatesKey, updatesQuery, type Update } from './queries'
import { UpdateForm } from './UpdateForm'

/** An update is kept as it was when its form opened, so that the text survives when someone else deletes it. */
type Side = { kind: 'write' } | { kind: 'edit'; update: Update }

export function UpdatesPage() {
  const client = useQueryClient()
  const query = useInfiniteQuery(updatesQuery)
  const address = useQuery(addressQuery)
  const products = useQuery(productsQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  const [deleting, setDeleting] = useState<Update>()
  const focusTop = () => heading.current?.focus()
  const form = useOpenForm<Side>(focusTop)
  const { editing } = form
  const isLost = useLostAccess(query.error, updatesKey)
  const pages = isLost ? undefined : query.data?.pages
  const items = pages?.flatMap((page) => page.items)
  const leftToday = pages?.[0]?.leftToday ?? 0

  const remove = useMutation({
    mutationFn: ({ id }: Update) => api.delete('/api/v1/brand/updates/{id}', { path: { id } }),
    onSettled: () => client.invalidateQueries({ queryKey: updatesQuery.queryKey }),
    onSuccess: () => {
      setDeleting(undefined)
      setNotice('ลบข่าวแล้ว')
    },
  })

  // Nothing says in advance that publishing is paused. The form says so once the server refuses.
  const obstacle =
    products.error instanceof ProblemDetailsError &&
    products.error.code === 'storefront_scope_denied'
      ? updateErrors.update_scope_denied
      : address.data && !address.data.slug
        ? addressRequired
        : undefined
  const isReady = !!items && !obstacle

  const open = (side: Side) => {
    setNotice('')
    form.open(side)
  }
  const formProps = {
    onUnsaved: form.setIsUnsaved,
    onSaved: (message: string) => {
      form.close()
      setNotice(message)
      focusTop()
    },
    onCancel: () => form.open(),
  }

  return (
    <div className="space-y-4">
      <title>ข่าวจากร้าน | Coffee Collective</title>
      <PageHeader
        title="ข่าวจากร้าน"
        headingRef={heading}
        notice={notice}
        description={
          <>
            ข่าวสั้นถึงผู้ที่ติดตามแบรนด์ แสดงทันทีโดยไม่ต้องรอตรวจสอบ
            {isReady &&
              (leftToday > 0
                ? ` วันนี้เขียนได้อีก ${leftToday} ข่าว`
                : ` วันนี้เขียนครบ ${dailyLimit} ข่าวแล้ว เขียนข่าวใหม่ได้พรุ่งนี้`)}
          </>
        }
        actions={
          isReady &&
          leftToday > 0 &&
          editing?.kind !== 'write' && (
            <Button onClick={() => open({ kind: 'write' })}>
              <Plus />
              เขียนข่าว
            </Button>
          )
        }
      />
      <InactiveNotice also="ผู้ติดตามจึงไม่เห็นข่าวของร้านด้วย" />
      {items && obstacle && (
        <p>
          <Status tone="wait">ยังเขียนไม่ได้</Status> {obstacle}
          {items.length > 0 && ' ระหว่างนี้ยังลบข่าวเดิมได้'}
        </p>
      )}
      <LoadState query={{ ...query, data: items }} loading="กำลังโหลดข่าว" texts={updateErrors} />
      {items && (
        <div
          className={
            editing ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
          }
        >
          {editing?.kind === 'write' && <UpdateForm key="write" {...formProps} />}
          {editing?.kind === 'edit' && (
            <UpdateForm key={editing.update.id} update={editing.update} {...formProps} />
          )}
          <div className="min-w-0 space-y-3 xl:order-first">
            <div className="overflow-clip rounded-plate border">
              {items.length === 0 ? (
                <p className="p-4">
                  ยังไม่มีข่าว
                  {!obstacle && ' เล่าเรื่องล่าสุดของร้าน เช่น สินค้าชุดใหม่หรือวันหยุดของร้าน'}
                </p>
              ) : (
                <Table label="ข่าวจากร้าน" columns={['เผยแพร่เมื่อ', 'ข่าว', 'สินค้า', '']}>
                  <Table.Body>
                    {items.map((update) => (
                      <UpdateRow
                        key={update.id}
                        update={update}
                        canEdit={!obstacle}
                        onEdit={() => open({ kind: 'edit', update })}
                        onDelete={() => {
                          setNotice('')
                          form.leave(() => {
                            remove.reset()
                            setDeleting(update)
                          })
                        }}
                      />
                    ))}
                  </Table.Body>
                </Table>
              )}
            </div>
            {query.hasNextPage && (
              <Button
                variant="quiet"
                loading={query.isFetchingNextPage}
                onClick={() => void query.fetchNextPage()}
              >
                แสดงเพิ่ม
              </Button>
            )}
          </div>
        </div>
      )}
      <ConfirmDialog
        open={!!deleting}
        title="ลบข่าวนี้ใช่ไหม"
        action="ยืนยันลบ"
        cancel="เก็บข่าวไว้"
        loading={remove.isPending}
        onCancel={() => setDeleting(undefined)}
        onConfirm={() => deleting && remove.mutate(deleting)}
        onClosed={focusTop}
      >
        <ErrorAlert error={remove.error} texts={updateErrors} />
        <p className="wrap-anywhere whitespace-pre-line">{deleting?.text}</p>
        <p>ผู้ติดตามจะไม่เห็นข่าวนี้อีก ลบแล้วนำกลับมาไม่ได้ และข่าวที่ลบยังนับในจำนวนข่าวของวันที่เผยแพร่</p>
      </ConfirmDialog>
      <ConfirmDialog {...form.discard}>
        <p>ข่าวที่เขียนไว้จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

function UpdateRow({
  update: { text, productId, productTitle, publishedAt, editedAt, isHidden },
  canEdit,
  onEdit,
  onDelete,
}: {
  update: Update
  canEdit: boolean
  onEdit: () => void
  onDelete: () => void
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
        <div className="flex flex-wrap gap-2 md:justify-end">
          {canEdit && (
            <Button variant="quiet" size="small" aria-label={`แก้ไข – ${time}`} onClick={onEdit}>
              <Pencil />
              แก้ไข
            </Button>
          )}
          <Button variant="quiet" size="small" aria-label={`ลบ – ${time}`} onClick={onDelete}>
            <Trash2 />
            ลบ
          </Button>
        </div>
      </Table.Cell>
    </Table.Row>
  )
}
