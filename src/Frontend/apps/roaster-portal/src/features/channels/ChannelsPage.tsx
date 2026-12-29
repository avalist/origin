import { ErrorAlert, LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Panel, Status, Table } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { KeyRound, Pencil, Plus, Trash2 } from 'lucide-react'
import { useRef, useState } from 'react'
import { api } from '../../shared/api'
import { channelTypeName, formatDay } from '../../shared/labels'
import { ChannelCode } from './ChannelCode'
import { ChannelForm } from './ChannelForm'
import { channelErrors, channelStates } from './labels'
import { channelsQuery, type Channel } from './queries'

type Side = { kind: 'add' } | { kind: 'change' | 'code'; id: string }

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

  const start = useMutation({
    mutationFn: ({ id }: Channel) =>
      api.post('/api/v1/brand/channels/{id}/checks', { path: { id } }),
    // The code is shown from the list, which holds it as long as it can be used.
    onError: refresh,
    onSuccess: async (_, { id }) => {
      await refresh()
      form.open({ kind: 'code', id })
    },
  })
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
    start.reset()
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
  const askCode = (channel: Channel) => {
    clear()
    if (channel.check?.code) form.open({ kind: 'code', id: channel.id })
    else form.leave(() => start.mutate(channel))
  }

  return (
    <div className="space-y-4">
      <title>ช่องทาง | Coffee Collective</title>
      <PageHeader
        title="ช่องทาง"
        headingRef={heading}
        notice={notice}
        description="หน้าร้านและโปรไฟล์ภายนอกของแบรนด์ ผู้ดูแลระบบตรวจด้วยรหัสที่คุณวางไว้ในหน้านั้น"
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
      <ErrorAlert error={start.error ?? gone ?? null} texts={channelErrors} />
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
          {editing?.kind === 'code' && chosen && (
            <ChannelCode
              key={chosen.id}
              channel={chosen}
              onSubmitted={saved}
              onFailed={failed}
              onClose={() => form.open()}
            />
          )}
          <Panel flush title="ช่องทางของแบรนด์" className="xl:order-first">
            {channels.length === 0 ? (
              <p className="px-4 pb-4">ยังไม่มีช่องทาง เพิ่มเว็บไซต์หรือโปรไฟล์ที่แบรนด์ใช้ขาย</p>
            ) : (
              <Table label="ช่องทางของแบรนด์" columns={['ช่องทาง', 'สถานะ', 'ใช้ได้ถึง', '']}>
                <Table.Body>
                  {channels.map((channel) => (
                    <ChannelRow
                      key={channel.id}
                      channel={channel}
                      isStarting={start.isPending && start.variables.id === channel.id}
                      isBusy={start.isPending}
                      onCode={() => askCode(channel)}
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
        <p>ผลตรวจและรหัสของช่องทางนี้จะใช้ไม่ได้อีก หากเพิ่มใหม่ต้องตรวจใหม่</p>
      </ConfirmDialog>
      <ConfirmDialog {...form.discard}>
        <p>ที่อยู่ที่กรอกไว้จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

function ChannelRow({
  channel,
  isStarting,
  isBusy,
  onCode,
  onChange,
  onRemove,
}: {
  channel: Channel
  isStarting: boolean
  isBusy: boolean
  onCode: () => void
  onChange: () => void
  onRemove: () => void
}) {
  const { type, address, verification, check } = channel
  const name = `${channelTypeName(type)} ${address}`
  // A channel can be refused and withdrawn at once, and each has a reason of its own.
  const reasons = [
    verification?.withdrawalReason && `เหตุผลที่ยกเลิก: ${verification.withdrawalReason}`,
    check?.refusalReason && `เหตุผลที่ไม่ผ่าน: ${check.refusalReason}`,
  ].filter((reason): reason is string => !!reason)
  const codeAction = !check?.code ? 'ขอรหัส' : check.status === 'open' ? 'ดูรหัสและขอให้ตรวจ' : 'ดูรหัส'
  return (
    <Table.Row>
      <Table.Head>
        {channelTypeName(type)}
        <span className="block min-w-44 font-normal wrap-anywhere">{address}</span>
      </Table.Head>
      <Table.Cell>
        <div className="flex flex-wrap gap-1.5">
          {channelStates(channel).map((state) => (
            <Status key={state.name} tone={state.tone}>
              {state.name}
            </Status>
          ))}
        </div>
        {reasons.map((reason) => (
          <span key={reason} className="mt-1 block text-sm wrap-anywhere whitespace-pre-line">
            {reason}
          </span>
        ))}
      </Table.Cell>
      <Table.Cell>
        {verification && verification.status !== 'withdrawn' ? (
          <>
            {/* A narrow table hides its column names. */}
            <span className="text-muted-foreground @min-[34rem]:hidden">ใช้ได้ถึง </span>
            {formatDay(verification.validUntil)}
          </>
        ) : (
          <span className="text-muted-foreground">ยังไม่มีผลตรวจ</span>
        )}
      </Table.Cell>
      <Table.Cell>
        <div className="flex flex-wrap gap-2 md:justify-end">
          <Button
            variant="quiet"
            size="small"
            aria-label={`${codeAction} – ${name}`}
            loading={isStarting}
            disabled={isBusy && !isStarting}
            onClick={onCode}
          >
            <KeyRound />
            {codeAction}
          </Button>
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
