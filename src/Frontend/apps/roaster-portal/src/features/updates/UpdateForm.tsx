import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Button, Field, Panel, Select, Textarea } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { HiddenNotice } from '../../shared/HiddenNotice'
import { textLength, updateErrors } from './labels'
import { productsQuery, updatesKey, updatesQuery, type Update } from './queries'

const schema = z.object({
  text: z
    .string()
    .trim()
    .min(1, 'เขียนข้อความก่อน')
    .max(textLength, `ยาวเกินไป ใช้ไม่เกิน ${textLength} ตัวอักษร`),
  productId: z.string(),
})
type Values = z.infer<typeof schema>

/** Writes an update, or edits one. Followers can read the result at once. */
export function UpdateForm({
  update,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  update?: Update
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const products = useQuery(productsQuery)
  const counterId = useId()
  /** What the person saw last, so that a newer change is not replaced unseen. */
  const [seen, setSeen] = useState(update)
  const start = { text: update?.text ?? '', productId: update?.productId ?? '' }
  const { register, control, handleSubmit, setFocus, formState } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: start,
  })
  const { errors } = formState
  useEffect(() => setFocus('text'), [setFocus])
  const { text = '', productId = '' } = useWatch({ control })
  const isUnsaved = text !== start.text || productId !== start.productId
  useEffect(() => onUnsaved(isUnsaved), [onUnsaved, isUnsaved])

  const save = useMutation({
    mutationFn: (values: Values) => {
      const body = { text: values.text, productId: values.productId || null }
      return seen
        ? api.put('/api/v1/brand/updates/{id}', {
            path: { id: seen.id },
            body: { ...body, version: seen.version },
          })
        : api.post('/api/v1/brand/updates', { body })
    },
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: updatesKey })
      onSaved(seen ? 'บันทึกข่าวแล้ว ผู้ติดตามเห็นข้อความใหม่ในวันเดิมของข่าว' : 'เผยแพร่ข่าวแล้ว ผู้ติดตามอ่านได้ทันที')
    },
    // Without an answer it may have been saved, and the limit, the product or the text can have changed.
    onError: async (error) => {
      await client.invalidateQueries({ queryKey: updatesKey })
      if (!(error instanceof ProblemDetailsError && error.code === 'update_changed')) return
      const latest = client
        .getQueryData(updatesQuery.queryKey)
        ?.pages.flatMap(({ items }) => items)
        .find(({ id }) => id === seen?.id)
      if (latest) setSeen(latest)
    },
  })

  const length = text.trim().length
  const title = update ? 'แก้ไขข่าว' : 'เขียนข่าว'
  const named = update?.productId
  const isListed = products.data?.some(({ id }) => id === named)
  return (
    <Panel title={title}>
      <form
        noValidate
        aria-label={title}
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => save.mutate(values))(event)}
      >
        {update?.isHidden && <HiddenNotice name="ข่าว" />}
        <ErrorAlert
          error={save.error}
          texts={updateErrors}
          hint={
            save.error instanceof ApiConnectionError
              ? 'รายการอาจสำเร็จแล้ว ดูรายการข่าวล่าสุดก่อนลองอีกครั้ง'
              : undefined
          }
        />
        {seen && seen.version !== update?.version && (
          <div className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
            <p className="font-medium">ข้อความล่าสุดที่บันทึกไว้</p>
            <p className="wrap-anywhere whitespace-pre-line">{seen.text}</p>
          </div>
        )}
        <div className="space-y-1">
          <Field label="ข้อความ" error={errors.text?.message}>
            {(props) => (
              <Textarea
                {...props}
                {...register('text')}
                aria-describedby={[props['aria-describedby'], counterId].filter(Boolean).join(' ')}
                rows={7}
              />
            )}
          </Field>
          <p
            id={counterId}
            className={`text-right text-sm ${length > textLength ? 'font-medium text-status-stop' : 'text-muted-foreground'}`}
          >
            {length} / {textLength} ตัวอักษร
          </p>
        </div>
        <Field label="สินค้าในข่าว (ไม่บังคับ)" error={errors.productId?.message}>
          {(props) => (
            <Select {...props} {...register('productId')} className="block w-full">
              <option value="">ไม่ระบุสินค้า</option>
              {/* It can stay after it stopped being published, and it is there before the others are loaded. */}
              {named && !isListed && (
                <option value={named}>{update.productTitle ?? 'สินค้าเดิม ไม่ได้เผยแพร่อยู่ตอนนี้'}</option>
              )}
              {products.data?.map(({ id, title }) => (
                <option key={id} value={id}>
                  {title}
                </option>
              ))}
            </Select>
          )}
        </Field>
        <LoadState query={products} loading="กำลังโหลดสินค้า" texts={updateErrors} />
        <p className="text-sm text-muted-foreground">
          ทุกคนที่ติดตามแบรนด์อ่านข่าวนี้ได้ทันที ห้ามกล่าวอ้างผลต่อสุขภาพ ที่อยู่เว็บในข้อความจะไม่กลายเป็นลิงก์
        </p>
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={save.isPending}>
            {update ? 'บันทึกและเผยแพร่ทันที' : 'เผยแพร่ทันที'}
          </Button>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
        </div>
      </form>
    </Panel>
  )
}
