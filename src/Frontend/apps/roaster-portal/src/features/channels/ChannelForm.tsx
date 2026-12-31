import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Field, Input, Panel, Select } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { channelTypeName, channelTypes } from '../../shared/labels'
import { channelErrors, channelHosts } from './labels'
import { channelsQuery, type Channel } from './queries'

const schema = z.object({
  type: z.string().min(1, 'เลือกประเภท'),
  // The server checks the rest, because it decides which hosts are public.
  address: z
    .string()
    .trim()
    .max(500, 'ใช้ไม่เกิน 500 ตัวอักษร')
    .regex(/^https:\/\/\S+$/i, 'กรอกที่อยู่ที่ขึ้นต้นด้วย https://'),
})

/** Adds a channel, or changes the address of one. The type stays, because another type is another channel. */
export function ChannelForm({
  channel,
  onUnsaved,
  onSaved,
  onFailed,
  onCancel,
}: {
  channel?: Channel
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onFailed: (error: Error) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const start = { type: channel?.type ?? '', address: channel?.address ?? '' }
  const { register, control, handleSubmit, setFocus, setError, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: start,
  })
  const isNew = !channel
  useEffect(() => setFocus(isNew ? 'type' : 'address'), [setFocus, isNew])
  const { type = '', address = '' } = useWatch({ control })
  const isUnsaved = type !== start.type || address !== start.address
  useEffect(() => onUnsaved(isUnsaved), [onUnsaved, isUnsaved])
  // The form also goes away when the channel was removed in another tab, and nothing can be saved then.
  useEffect(() => () => onUnsaved(false), [onUnsaved])

  const save = useMutation({
    mutationFn: async (values: z.infer<typeof schema>) => {
      if (!channel) return api.post('/api/v1/brand/channels', { body: values })
      await api.put('/api/v1/brand/channels/{id}', {
        path: { id: channel.id },
        body: { address: values.address },
      })
    },
    // Without an answer the change may have been saved, so the list is read again either way.
    onSettled: () => client.invalidateQueries({ queryKey: channelsQuery.queryKey }),
    onSuccess: (added, values) => {
      const name = channelTypeName(values.type)
      // The answer to a change has no status. The list, which is read again, shows it.
      if (!added) onSaved(`บันทึกที่อยู่ของ ${name} แล้ว`)
      else if (added.status === 'live') onSaved(`เพิ่ม ${name} แล้ว ใช้งานได้ทันที`)
      else onSaved(`เพิ่ม ${name} แล้ว ช่องทางนี้ต้องผ่านการตรวจสอบก่อน จึงจะใช้งานได้`)
    },
    onError: (error, values) => {
      onFailed(error)
      if (!(error instanceof ProblemDetailsError && error.fieldErrors.address)) return
      const host = channelHosts[values.type]
      setError(
        'address',
        {
          message: host
            ? `ใช้ที่อยู่เต็มของ ${host} ลิงก์แบบย่อใช้ไม่ได้`
            : 'ใช้ที่อยู่ https ที่เปิดได้สาธารณะ และไม่มีชื่อผู้ใช้หรือพอร์ต',
        },
        { shouldFocus: true },
      )
    },
  })

  const title = channel ? `เปลี่ยนที่อยู่ ${channelTypeName(channel.type)}` : 'เพิ่มช่องทาง'
  return (
    <Panel title={title}>
      <form
        noValidate
        aria-label={title}
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => save.mutate(values))(event)}
      >
        <ErrorAlert error={save.error} texts={channelErrors} />
        {!channel && (
          <Field label="ประเภท" error={formState.errors.type?.message}>
            {(props) => (
              <Select {...props} {...register('type')} className="block w-full">
                <option value="">เลือกประเภท</option>
                {channelTypes.map((value) => (
                  <option key={value} value={value}>
                    {channelTypeName(value)}
                  </option>
                ))}
              </Select>
            )}
          </Field>
        )}
        <Field label="ที่อยู่หน้าร้านหรือโปรไฟล์" error={formState.errors.address?.message}>
          {(props) => (
            <Input
              {...props}
              {...register('address')}
              type="url"
              autoComplete="off"
              placeholder={`https://${channelHosts[type] ?? 'example.com'}/…`}
            />
          )}
        </Field>
        {channel &&
          (channel.status === 'live' ? (
            <p className="text-sm text-muted-foreground">
              หน้าร้านที่แสดงช่องทางนี้จะเปลี่ยนไปใช้ที่อยู่ใหม่ด้วย บางที่อยู่ต้องผ่านการตรวจสอบก่อน ดูผลได้ที่สถานะหลังบันทึก
            </p>
          ) : (
            <p className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
              ที่อยู่ใหม่ต้องผ่านการตรวจสอบก่อน ช่องทางนี้จึงจะใช้งานได้
            </p>
          ))}
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={save.isPending}>
            {channel ? 'บันทึกที่อยู่' : 'เพิ่มช่องทาง'}
          </Button>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
        </div>
      </form>
    </Panel>
  )
}
