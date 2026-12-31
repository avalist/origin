import { ErrorAlert } from '@origin/account'
import { Button, ConfirmDialog, Field, FieldError, FormActions, Textarea } from '@origin/ui'
import type { UseMutationResult } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import type { FieldValues, UseFormRegisterReturn, UseFormReturn } from 'react-hook-form'
import { z } from 'zod'

/** What every form of this page is given by the page. */
export interface FormProps {
  brandId: string
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
  focusTop: () => void
}

interface Question {
  title: string
  text: string
  action: string
}

/** The frame of a decision: what it does, its fields, and a question first where it cannot be undone. */
export function ReviewForm<Values extends FieldValues>({
  title,
  description,
  action,
  form,
  decision,
  texts,
  isOver,
  overText = 'รายการนี้ไม่รอผลแล้ว',
  confirm,
  onUnsaved,
  onCancel,
  focusTop,
  children,
}: {
  title: string
  description?: ReactNode
  action: string
  form: UseFormReturn<Values, unknown, Values>
  decision: UseMutationResult<unknown, Error, Values>
  /** Messages by code, as in ErrorAlert. */
  texts: Record<string, string>
  /** What the form is about no longer waits for it. What was typed stays, so that it can be copied. */
  isOver: boolean
  /** Says that it is over. */
  overText?: string
  /** Nothing if these values need no question. */
  confirm?: (values: Values) => Question | undefined
  children: ReactNode
} & Pick<FormProps, 'onUnsaved' | 'onCancel' | 'focusTop'>) {
  const titleId = useId()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const { isDirty } = form.formState
  useEffect(() => onUnsaved(isDirty), [onUnsaved, isDirty])
  const [asked, setAsked] = useState<Question & { values: Values }>()

  const submit = form.handleSubmit((values) => {
    if (isOver) return
    const question = confirm?.(values)
    if (question) {
      decision.reset()
      setAsked({ ...question, values })
    } else decision.mutate(values)
  })

  return (
    <>
      <form
        noValidate
        aria-labelledby={titleId}
        className="border-t"
        onSubmit={(event) => void submit(event)}
      >
        <div className="max-w-2xl space-y-4 px-4 py-4">
          <h3 ref={heading} id={titleId} tabIndex={-1} className="font-semibold wrap-anywhere">
            {title}
          </h3>
          {description}
          <ErrorAlert error={decision.error} texts={texts} />
          {children}
          {isOver && <p className="font-medium">{overText} ปิดแบบฟอร์มเพื่อดูข้อมูลล่าสุด</p>}
        </div>
        <FormActions note={isDirty ? 'ยังไม่ได้บันทึก' : ''}>
          <Button variant="quiet" onClick={onCancel}>
            ยกเลิก
          </Button>
          <Button type="submit" loading={decision.isPending} disabled={isOver}>
            {action}
          </Button>
        </FormActions>
      </form>
      <ConfirmDialog
        open={!!asked}
        title={asked?.title ?? ''}
        action={asked?.action ?? ''}
        cancel="กลับไปแก้ไข"
        loading={decision.isPending}
        onCancel={() => setAsked(undefined)}
        onConfirm={() =>
          asked && decision.mutate(asked.values, { onSettled: () => setAsked(undefined) })
        }
        onClosed={() => {
          // A saved form is gone from the page.
          if (heading.current) heading.current.focus()
          else focusTop()
        }}
      >
        <p>{asked?.text}</p>
      </ConfirmDialog>
    </>
  )
}

export const reasonSchema = z
  .string()
  .trim()
  .min(10, 'ใช้อย่างน้อย 10 ตัวอักษร')
  .max(1000, 'ใช้ไม่เกิน 1,000 ตัวอักษร')

export interface Choice {
  value: string
  name: string
  description: string
  /** Why it cannot be chosen now. */
  obstacle?: string
}

/** The possible results of a review, or other decisions, each with what it does. */
export function DecisionChoices({
  legend = 'ผลการตรวจสอบ',
  choices,
  error,
  field,
}: {
  legend?: string
  choices: Choice[]
  error?: string
  field: UseFormRegisterReturn
}) {
  const errorId = useId()
  return (
    <fieldset className="space-y-1" aria-describedby={error ? errorId : undefined}>
      <legend className="font-medium">{legend}</legend>
      {choices.map(({ value, name, description, obstacle }) => (
        <label
          key={value}
          className="flex min-h-9 items-start gap-2.5 py-1.5 pointer-coarse:min-h-11"
        >
          <input
            type="radio"
            value={value}
            disabled={!!obstacle}
            className="mt-1 size-4 shrink-0"
            {...field}
          />
          <span className="min-w-0">
            {name}{' '}
            <span className="block text-sm text-muted-foreground">{obstacle ?? description}</span>
          </span>
        </label>
      ))}
      {error && <FieldError id={errorId}>{error}</FieldError>}
    </fieldset>
  )
}

export const ReasonField = ({
  reader = 'เจ้าของแบรนด์',
  error,
  field,
}: {
  /** Who sees the reason. */
  reader?: string
  error?: string
  field: UseFormRegisterReturn
}) => (
  <Field label={`เหตุผลที่${reader}จะเห็น (10 ถึง 1,000 ตัวอักษร)`} error={error}>
    {(control) => <Textarea {...control} {...field} rows={4} />}
  </Field>
)
