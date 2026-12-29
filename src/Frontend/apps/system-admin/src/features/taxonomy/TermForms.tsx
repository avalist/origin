import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Checkbox, ConfirmDialog, Field, Input, Panel } from '@origin/ui'
import { useEffect, useId, useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { taxonomyErrors, termState } from './labels'
import { useTermChange, type Term, type TermList } from './queries'

interface FormProps {
  list: TermList
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}

/** These mirror the server's rules, which decide. */
const label = z.string().trim().min(1, 'กรอกชื่อที่แสดง').max(100, 'ใช้ไม่เกิน 100 ตัวอักษร')
const newTerm = z.object({
  label,
  code: z
    .string()
    .trim()
    .min(1, 'กรอกรหัส')
    .max(40, 'ใช้ไม่เกิน 40 ตัวอักษร')
    .regex(
      /^[a-z][a-z0-9]*(?:_[a-z0-9]+)*$/,
      'ใช้ a-z ตัวเล็ก ตัวเลข และ _ คั่นระหว่างคำ โดยขึ้นต้นด้วยตัวอักษร',
    ),
})
const changedTerm = z.object({ label, retired: z.boolean() })

const isCodeUsed = (error: Error | null) =>
  error instanceof ProblemDetailsError && error.code === 'taxonomy_code_used'

export function AddTerm({ list, onUnsaved, onSaved, onCancel }: FormProps) {
  const form = useForm({
    resolver: zodResolver(newTerm),
    defaultValues: { label: '', code: '' },
  })
  const { setFocus } = form
  const { errors, isDirty } = form.formState
  useEffect(() => setFocus('label'), [setFocus])
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  const add = useTermChange(
    list,
    (body: z.infer<typeof newTerm>) =>
      api.post('/api/v1/admin/taxonomy', { body: { ...list, ...body } }),
    (term) => onSaved(`เพิ่ม ${term.label} แล้ว`),
  )
  const submit = form.handleSubmit((values) =>
    add.mutate(values, {
      onError: (error) => {
        if (isCodeUsed(error))
          form.setError(
            'code',
            { message: taxonomyErrors.taxonomy_code_used },
            { shouldFocus: true },
          )
      },
    }),
  )

  return (
    <Panel title="เพิ่มคำ">
      <form noValidate className="space-y-4" onSubmit={(event) => void submit(event)}>
        {!isCodeUsed(add.error) && <ErrorAlert error={add.error} texts={taxonomyErrors} />}
        <Field label="ชื่อที่แสดง" error={errors.label?.message}>
          {(control) => <Input {...control} {...form.register('label')} autoComplete="off" />}
        </Field>
        <Field label="รหัส (เปลี่ยนภายหลังไม่ได้)" error={errors.code?.message}>
          {(control) => (
            <Input
              {...control}
              {...form.register('code')}
              autoComplete="off"
              autoCapitalize="none"
              spellCheck={false}
              placeholder="เช่น chiang_mai"
            />
          )}
        </Field>
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={add.isPending}>
            เพิ่มคำ
          </Button>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
        </div>
      </form>
    </Panel>
  )
}

/** `term` follows the server. The form keeps the version it started from until the operator loads a newer one. */
export function EditTerm({ list, term, onUnsaved, onSaved, onCancel }: { term: Term } & FormProps) {
  const [base, setBase] = useState(term)
  const [asking, setAsking] = useState(false)
  const hintId = useId()
  const form = useForm({
    resolver: zodResolver(changedTerm),
    defaultValues: { label: term.label, retired: term.retired },
  })
  const { setFocus } = form
  const { errors, isDirty } = form.formState
  useEffect(() => setFocus('label'), [setFocus])
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  const save = useTermChange(
    list,
    (body: z.infer<typeof changedTerm>) =>
      api.put('/api/v1/admin/taxonomy/{termId}', {
        path: { termId: term.id },
        body: { ...body, version: base.version },
      }),
    (saved) => onSaved(`บันทึก ${saved.label} แล้ว`),
  )
  // While saving, a newer version is this form's own.
  const isStale = !save.isPending && term.version !== base.version

  const load = () => {
    form.reset({ label: term.label, retired: term.retired })
    save.reset()
    setBase(term)
    setAsking(false)
  }
  const submit = form.handleSubmit((values) => {
    if (!isStale) save.mutate(values)
  })

  return (
    <Panel title={`แก้ไข ${base.label}`}>
      <form noValidate className="space-y-4" onSubmit={(event) => void submit(event)}>
        <ErrorAlert error={save.error} texts={taxonomyErrors} />
        {isStale && (
          <div
            role="status"
            className="space-y-2 rounded-thumb bg-status-wait-bg px-3 py-2 break-words text-status-wait"
          >
            <p>
              ค่าล่าสุดในระบบ:{' '}
              <span className="font-semibold">
                {term.label} ({termState(term.retired).name})
              </span>
            </p>
            <p>โหลดค่าล่าสุดก่อน จึงจะบันทึกได้</p>
          </div>
        )}
        <Field label="ชื่อที่แสดง" error={errors.label?.message}>
          {(control) => <Input {...control} {...form.register('label')} autoComplete="off" />}
        </Field>
        <p className="text-sm text-muted-foreground">
          แก้คำสะกดหรือคำแปลได้ แต่ความหมายต้องเหมือนเดิม หากความหมายเปลี่ยน ให้เลิกใช้คำนี้แล้วเพิ่มคำใหม่
        </p>
        <div>
          <label className="flex min-h-9 items-center gap-2.5 pointer-coarse:min-h-11">
            <Controller
              control={form.control}
              name="retired"
              render={({ field }) => (
                <Checkbox
                  ref={field.ref}
                  checked={field.value}
                  onCheckedChange={(checked) => field.onChange(checked === true)}
                  onBlur={field.onBlur}
                  aria-describedby={hintId}
                />
              )}
            />
            เลิกใช้คำนี้
          </label>
          <p id={hintId} className="text-sm text-muted-foreground">
            แบรนด์จะเลือกคำที่เลิกใช้ไม่ได้ สินค้าที่ใช้คำนี้อยู่ยังแสดงคำเดิม แต่ต้องเลือกคำอื่นแทนก่อนข้อมูลจะครบ
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {isStale ? (
            <Button key="load" onClick={() => (isDirty ? setAsking(true) : load())}>
              โหลดค่าล่าสุด
            </Button>
          ) : (
            <Button key="save" type="submit" loading={save.isPending}>
              บันทึก
            </Button>
          )}
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
        </div>
      </form>
      <ConfirmDialog
        open={asking}
        title="แทนที่สิ่งที่กรอกด้วยค่าล่าสุดใช่ไหม"
        action="แทนที่ด้วยค่าล่าสุด"
        cancel="กลับไปแก้ไขต่อ"
        onCancel={() => setAsking(false)}
        onConfirm={load}
        onClosed={() => setFocus('label')}
      >
        <p>สิ่งที่กรอกไว้และยังไม่ได้บันทึกจะหายไป</p>
      </ConfirmDialog>
    </Panel>
  )
}
