import { ErrorAlert, LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Panel, Status, Table } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { api } from '../../shared/api'
import { channelTypeName } from '../../shared/labels'
import { ChannelForm } from './ChannelForm'
import { channelErrors, channelState, reviewCause } from './labels'
import { channelsQuery, type Channel } from './queries'

type Side = { kind: 'add' } | { kind: 'change'; id: string }

export function ChannelsPage() {
  const query = useQuery(channelsQuery)
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  /** Kept here, because the form that failed is gone together with its channel. */
  const [gone, setGone] = useState<Error>()
  const [removing, setRemoving] = useState<Channel>()
  const focusTop = () => heading.current?.focus()
  const form = useOpenForm<Side>(focusTop)
  const { editing } = form
  const refresh = () => client.invalidateQueries({ queryKey: channelsQuery.queryKey })

  const remove = useMutation({
    mutationFn: ({ id }: Channel) => api.delete('/api/v1/brand/channels/{id}', { path: { id } }),
    onSettled: refresh,
    onSuccess: (_, { type }) => {
      setRemoving(undefined)
      setNotice(`นำ ${channelTypeName(type)} ออกแล้ว`)
    },
  })

  const channels = query.data
  const chosen =
    editing && editing.kind !== 'add' ? channels?.find(({ id }) => id === editing.id) : undefined
  const isOpen = editing?.kind === 'add' || !!chosen
  const clear = () => {
    setNotice('')
    setGone(undefined)
  }
  const failed = (error: Error) => {
    if (!(error instanceof ProblemDetailsError && error.code === 'channel_unknown')) return
    form.close()
    setGone(error)
  }
  const open = (side: Side) => {
    clear()
    form.open(side)
  }
  const saved = (message: string) => {
    form.close()
    setNotice(message)
    focusTop()
  }

  return (
    <div className="space-y-4">
      <title>ช่องทาง | Coffee Collective</title>
      <PageHeader
        title="ช่องทาง"
        headingRef={heading}
        notice={notice}
        description="หน้าร้านและโปรไฟล์ภายนอกของแบรนด์ เพิ่มแล้วใช้งานได้ทันที ยกเว้นบางรายการที่ผู้ดูแลระบบต้องตรวจสอบก่อน"
        actions={
          channels &&
          editing?.kind !== 'add' && (
            <Button onClick={() => open({ kind: 'add' })}>
              <Plus />
              เพิ่มช่องทาง
            </Button>
          )
        }
      />
      <LoadState query={query} loading="กำลังโหลดช่องทาง" />
      <ErrorAlert error={gone ?? null} texts={channelErrors} />
      {channels && (
        <div
          className={
            isOpen ? 'grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_24rem]' : undefined
          }
        >
          {editing?.kind === 'add' && (
            <ChannelForm
              key="add"
              onUnsaved={form.setIsUnsaved}
              onSaved={saved}
              onFailed={failed}
              onCancel={() => form.open()}
            />
          )}
          {editing?.kind === 'change' && chosen && (
            <ChannelForm
              key={chosen.id}
              channel={chosen}
              onUnsaved={form.setIsUnsaved}
              onSaved={saved}
              onFailed={failed}
              onCancel={() => form.open()}
            />
          )}
          <Panel flush title="ช่องทางของแบรนด์" className="xl:order-first">
            {channels.length === 0 ? (
              <p className="px-4 pb-4">ยังไม่มีช่องทาง เพิ่มเว็บไซต์หรือโปรไฟล์ที่แบรนด์ใช้ขาย</p>
            ) : (
              <Table label="ช่องทางของแบรนด์" columns={['ช่องทาง', 'สถานะ', '']}>
                <Table.Body>
                  {channels.map((channel) => (
                    <ChannelRow
                      key={channel.id}
                      channel={channel}
                      onChange={() => open({ kind: 'change', id: channel.id })}
                      onRemove={() => {
                        clear()
                        form.leave(() => {
                          remove.reset()
                          setRemoving(channel)
                        })
                      }}
                    />
                  ))}
                </Table.Body>
              </Table>
            )}
          </Panel>
        </div>
      )}
      <ConfirmDialog
        open={!!removing}
        title={`นำ ${channelTypeName(removing?.type ?? '')} ออกใช่ไหม`}
        action="ยืนยันนำออก"
        cancel="เก็บช่องทางไว้"
        loading={remove.isPending}
        onCancel={() => {
          remove.reset()
          setRemoving(undefined)
        }}
        onConfirm={() => removing && remove.mutate(removing)}
        onClosed={focusTop}
      >
        <ErrorAlert error={remove.error} texts={channelErrors} />
        <p className="wrap-anywhere">{removing?.address}</p>
        <p>
          หน้าร้านจะไม่แสดงช่องทางนี้อีก
          {removing && removing.status !== 'live' && ' หากเพิ่มที่อยู่เดิมใหม่ ยังต้องผ่านการตรวจสอบก่อน'}
        </p>
      </ConfirmDialog>
      <ConfirmDialog {...form.discard}>
        <p>ที่อยู่ที่กรอกไว้จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

function ChannelRow({
  channel: { type, address, status, reviewCause: cause, reviewReason, decisionReason },
  onChange,
  onRemove,
}: {
  channel: Channel
  onChange: () => void
  onRemove: () => void
}) {
  const name = `${channelTypeName(type)} ${address}`
  const state = channelState(status)
  // The cause and the reasons stay after a channel has passed, when they say nothing about it any more.
  const details =
    status === 'live'
      ? []
      : [
          cause && `สาเหตุที่ตรวจสอบ: ${reviewCause(cause)}`,
          reviewReason && `เหตุผลจากผู้ดูแลระบบ: ${reviewReason}`,
          decisionReason && `เหตุผลที่ไม่ผ่าน: ${decisionReason}`,
          state.next,
        ].filter((text) => !!text)
  return (
    <Table.Row>
      <Table.Head>
        {channelTypeName(type)}
        <span className="block min-w-44 font-normal wrap-anywhere">{address}</span>
      </Table.Head>
      <Table.Cell>
        <Status tone={state.tone}>{state.name}</Status>
        {details.map((text) => (
          <span key={text} className="mt-1 block text-sm wrap-anywhere whitespace-pre-line">
            {text}
          </span>
        ))}
      </Table.Cell>
      <Table.Cell>
        <div className="flex flex-wrap gap-2 md:justify-end">
          <Button variant="quiet" size="small" aria-label={`เปลี่ยน – ${name}`} onClick={onChange}>
            <Pencil />
            เปลี่ยน
          </Button>
          <Button variant="quiet" size="small" aria-label={`นำออก – ${name}`} onClick={onRemove}>
            <Trash2 />
            นำออก
          </Button>
        </div>
      </Table.Cell>
    </Table.Row>
  )
}
