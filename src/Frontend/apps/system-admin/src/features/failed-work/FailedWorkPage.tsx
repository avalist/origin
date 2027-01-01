import { ErrorAlert, LoadState } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import {
  Button,
  ConfirmDialog,
  Facts,
  Field,
  FormActions,
  PageHeader,
  Panel,
  Status,
  Table,
  Textarea,
} from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { formatTime } from '../../shared/time'
import { useOpenForm } from '@origin/ui/use-open-form'
import { failedWorkKey, useFailedWork, type FailedWork } from './queries'

// A value from a newer API is shown as it is, so that it is never hidden.
const types: Record<string, string> = {
  'operations.activity_paused.v1': 'แจ้งผู้ดูแลเรื่องหยุดกิจกรรม',
  'operations.activity_reopened.v1': 'แจ้งผู้ดูแลเรื่องเปิดกิจกรรมอีกครั้ง',
  'seller.invitation_issued.v1': 'เตรียมอีเมลคำเชิญ',
  'seller.verification_submitted.v1': 'แจ้งผู้ดูแลเรื่องแบรนด์รอการตรวจสอบ',
  'seller.verification_decided.v1': 'เตรียมอีเมลแจ้งผลการตรวจสอบแบรนด์',
  'seller.channel_submitted.v1': 'แจ้งผู้ดูแลเรื่องช่องทางรอการตรวจสอบ',
  'seller.channel_decided.v1': 'เตรียมอีเมลแจ้งข่าวเรื่องการตรวจสอบช่องทาง',
  'seller.evidence_removed.v1': 'ลบไฟล์เอกสารที่นำออกแล้ว',
  'catalogue.listing_submitted.v1': 'แจ้งผู้ดูแลเรื่องสินค้ารอการตรวจสอบ',
  'catalogue.listing_decided.v1': 'เตรียมอีเมลแจ้งข่าวเรื่องการตรวจสอบสินค้า',
  'catalogue.listing_published.v1': 'ตรวจแคมเปญที่มีสินค้าฉบับใหม่',
  'campaigns.campaign_submitted.v1': 'แจ้งผู้ดูแลเรื่องแคมเปญรอการตรวจสอบ',
  'campaigns.campaign_decided.v1': 'เตรียมอีเมลแจ้งข่าวเรื่องการตรวจสอบแคมเปญ',
  'campaigns.campaign_outdated.v1': 'แจ้งผู้ดูแลเรื่องแคมเปญต้องอนุมัติอีกครั้ง',
  'content.image_reservation_expired.v1': 'ลบภาพหน้าร้านที่อัปโหลดไม่เสร็จ',
  'content.image_removed.v1': 'ลบไฟล์ภาพหน้าร้านที่นำออกแล้ว',
  'content.storefront_publish_requested.v1': 'รับฉบับหน้าร้านที่ขอเผยแพร่',
  'content.storefront_publish_overdue.v1': 'ปิดคำขอเผยแพร่หน้าร้านที่ค้างเกินเวลา',
  'notification.email_requested.v1': 'ส่งอีเมล',
}
const typeName = (type: string) => types[type] ?? type

const errors = {
  item_not_replayable: 'ส่งงานนี้ทำใหม่ไม่ได้แล้ว อาจมีผู้ดูแลคนอื่นส่งไปก่อน ตรวจสอบรายการล่าสุด',
  not_found: 'ไม่พบงานนี้แล้ว ตรวจสอบรายการล่าสุด',
}

const WorkStatus = ({ state }: { state: string }) =>
  state === 'failed' ? (
    <Status tone="stop">ล้มเหลว</Status>
  ) : (
    <Status tone="wait">{state === 'quarantined' ? 'กักไว้' : state}</Status>
  )

export function FailedWorkPage() {
  const work = useFailedWork()
  const heading = useRef<HTMLHeadingElement>(null)
  const focusTop = () => heading.current?.focus()
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const form = useOpenForm<FailedWork>(focusTop)
  const { editing } = form
  const items = work.data?.pages.flatMap((page) => page.items)

  return (
    <div className="space-y-4">
      <title>งานที่ล้มเหลว | Coffee Collective</title>
      <PageHeader
        title="งานที่ล้มเหลว"
        headingRef={heading}
        description="งานเบื้องหลังที่ระบบหยุดลองเองแล้ว และงานที่กักไว้เพราะมาจากช่วงก่อนการกู้คืนระบบ"
        notice={notice}
      />
      <LoadState query={work} loading="กำลังโหลดงานที่ล้มเหลว" />
      <div
        className={
          editing ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_26rem]' : undefined
        }
      >
        {editing && (
          <Replay
            key={editing.id}
            item={editing}
            onUnsaved={form.setIsUnsaved}
            onCancel={() => form.open()}
            onSent={() => {
              form.close()
              setNotice(`ส่งงาน “${typeName(editing.type)}” กลับเข้าคิวแล้ว`)
            }}
          />
        )}
        <div className="min-w-0 space-y-3 xl:order-first">
          {items?.length === 0 && <p>ไม่มีงานที่ต้องจัดการ</p>}
          {items && items.length > 0 && (
            <div className="overflow-clip rounded-plate border">
              <Table
                label="งานที่ล้มเหลว"
                columns={['งาน', 'สถานะ', 'เกิดขึ้นเมื่อ', 'ลองแล้ว', 'ข้อผิดพลาด', '']}
              >
                <Table.Body>
                  {items.map((item) => (
                    <Table.Row
                      key={`${item.module}/${item.id}`}
                      className={item.id === editing?.id ? 'bg-card' : undefined}
                    >
                      <Table.Head>{typeName(item.type)}</Table.Head>
                      <Table.Cell>
                        <WorkStatus state={item.state} />
                      </Table.Cell>
                      <Table.Cell className="text-muted-foreground">
                        {formatTime(item.occurredAt)}
                      </Table.Cell>
                      <Table.Cell className="whitespace-nowrap text-muted-foreground">
                        {item.attempts} ครั้ง
                      </Table.Cell>
                      <Table.Cell className="text-sm wrap-anywhere text-muted-foreground">
                        {item.errorCode}
                      </Table.Cell>
                      <Table.Cell className="text-right">
                        <Button
                          variant="quiet"
                          size="small"
                          aria-label={`ส่งทำใหม่ – ${typeName(item.type)} ${formatTime(item.occurredAt)}`}
                          disabled={item.id === editing?.id}
                          onClick={() => {
                            setNotice('')
                            form.open(item)
                          }}
                        >
                          ส่งทำใหม่
                        </Button>
                      </Table.Cell>
                    </Table.Row>
                  ))}
                </Table.Body>
              </Table>
            </div>
          )}
          {work.hasNextPage && (
            <Button
              variant="quiet"
              size="small"
              loading={work.isFetchingNextPage}
              onClick={() => void work.fetchNextPage()}
            >
              ดูงานก่อนหน้า
            </Button>
          )}
        </div>
      </div>
      <ConfirmDialog {...form.discard}>
        <p>เหตุผลที่กรอกไว้จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

const schema = z.object({
  reason: z.string().trim().min(10, 'ใช้อย่างน้อย 10 ตัวอักษร').max(300, 'ใช้ไม่เกิน 300 ตัวอักษร'),
})

function Replay({
  item,
  onUnsaved,
  onCancel,
  onSent,
}: {
  item: FailedWork
  onUnsaved: (isUnsaved: boolean) => void
  onCancel: () => void
  onSent: () => void
}) {
  const client = useQueryClient()
  const { register, handleSubmit, setFocus, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { reason: '' },
  })
  const { isDirty } = formState
  useEffect(() => setFocus('reason'), [setFocus])
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  const replay = useMutation({
    mutationFn: (body: z.infer<typeof schema>) =>
      api.post('/api/v1/admin/failed-work/{module}/{id}/replay', {
        path: { module: item.module, id: item.id },
        body,
      }),
    // Without an answer the item may be in the queue again, so the list is read again either way.
    onSettled: () => client.invalidateQueries({ queryKey: failedWorkKey }),
    onSuccess: onSent,
  })
  return (
    <Panel flush title="ส่งงานทำใหม่" className="xl:sticky xl:top-5">
      <Facts
        items={[
          ['งาน', typeName(item.type)],
          ['สถานะ', <WorkStatus key="state" state={item.state} />],
          ...(item.failedAt ? [['ล้มเหลวเมื่อ', formatTime(item.failedAt)] as [string, string]] : []),
          ['โมดูล', item.module],
          ['รหัสงาน', item.id],
        ]}
      />
      <form
        noValidate
        aria-label="ส่งงานทำใหม่"
        className="border-t"
        onSubmit={(event) => void handleSubmit((values) => replay.mutate(values))(event)}
      >
        <div className="space-y-4 px-4 py-4">
          <p>งานจะกลับเข้าคิวและเริ่มนับจำนวนครั้งใหม่ ส่วนที่ทำสำเร็จไปแล้วจะไม่ทำซ้ำ</p>
          <ErrorAlert error={replay.error} texts={errors} />
          <Field label="เหตุผล (10 ถึง 300 ตัวอักษร)" error={formState.errors.reason?.message}>
            {(control) => <Textarea {...control} {...register('reason')} />}
          </Field>
        </div>
        <FormActions note="">
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
          <Button type="submit" loading={replay.isPending}>
            ส่งทำใหม่
          </Button>
        </FormActions>
      </form>
    </Panel>
  )
}
