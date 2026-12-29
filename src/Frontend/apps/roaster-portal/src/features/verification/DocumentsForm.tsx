import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Checkbox, Field, FormActions, Input, Textarea } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { api } from '../../shared/api'
import { formatDay } from '../../shared/labels'
import { documentName, verificationErrors } from './labels'
import { verificationQuery, type Submission, type Verification } from './queries'

interface Expiry {
  expiresOn: string
  neverExpires: boolean
}
interface Answers {
  expiries: Record<string, Expiry>
  reason: string
  isConfirmed: boolean
}

const toAnswers = ({
  documents,
  noFoodPermitReason,
  contentRightsConfirmed,
}: Submission): Answers => ({
  expiries: Object.fromEntries(
    documents.map(({ fileId, expiresOn, neverExpires }) => [
      fileId,
      { expiresOn: expiresOn ?? '', neverExpires },
    ]),
  ),
  reason: noFoodPermitReason ?? '',
  isConfirmed: contentRightsConfirmed,
})

const isSame = (one: unknown, other: unknown) => JSON.stringify(one) === JSON.stringify(other)
const expiryText = ({ expiresOn, neverExpires }: Expiry) =>
  neverExpires ? 'ไม่มีวันหมดอายุ' : expiresOn ? formatDay(expiresOn) : 'ยังไม่ได้ระบุ'

/** Keeps what was typed here. What was not touched follows the newer value, and the rest is named. */
function merge(typed: Answers, start: Answers, newer: Answers, nameOf: (id: string) => string) {
  const clashes: string[] = []
  const pick = <T,>(mine: T, before: T, now: T, describe: () => string) => {
    if (isSame(mine, before)) return now
    if (!isSame(now, before) && !isSame(now, mine)) clashes.push(describe())
    return mine
  }
  const expiries = Object.fromEntries(
    Object.entries(newer.expiries).map(([id, now]) => [
      id,
      pick(
        typed.expiries[id],
        start.expiries[id],
        now,
        () => `${nameOf(id)}: ${expiryText(now)}`,
      ) ?? now,
    ]),
  )
  const reason = pick(
    typed.reason,
    start.reason,
    newer.reason,
    () => `เหตุผลที่ไม่ต้องมีใบอนุญาต: ${newer.reason || 'ว่าง'}`,
  )
  // Of two answers only one can differ from both, so this never clashes.
  const isConfirmed = pick(typed.isConfirmed, start.isConfirmed, newer.isConfirmed, () => '')
  return { answers: { expiries, reason, isConfirmed }, clashes }
}

/** The names of the files by id, numbered within their kind as in the list. */
function fileNames({ documents }: Submission) {
  const counts: Record<string, number> = {}
  return new Map(
    documents.map(({ fileId, type }) => {
      counts[type] = (counts[type] ?? 0) + 1
      return [fileId, `${documentName(type)} ไฟล์ที่ ${counts[type]}`]
    }),
  )
}

/** The dates of the files, and the answers that no file gives. */
export function DocumentsForm({
  draft,
  checklist,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  draft: Submission
  checklist: Verification['checklist']
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const form = useRef<HTMLFormElement>(null)
  const reasonInput = useRef<HTMLTextAreaElement>(null)
  // What the owner started from. A newer change, such as from another tab, must not be overwritten unseen.
  const [base, setBase] = useState(draft)
  const [answers, setAnswers] = useState(() => toAnswers(draft))
  const [clashes, setClashes] = useState<string[]>([])
  const [reasonError, setReasonError] = useState<string>()
  const start = toAnswers(base)
  const names = fileNames(base)
  const isUnsaved = !isSame(answers, start)
  const rules = checklist.items.map(({ rule }) => rule)

  useEffect(() => form.current?.querySelector<HTMLElement>('input, textarea, button')?.focus(), [])
  useEffect(() => onUnsaved(isUnsaved), [onUnsaved, isUnsaved])
  useEffect(() => () => onUnsaved(false), [onUnsaved])

  const save = useMutation({
    mutationFn: () =>
      api.put('/api/v1/brand/verification/draft/documents', {
        body: {
          version: base.version,
          documents: Object.entries(answers.expiries).map(
            ([fileId, { expiresOn, neverExpires }]) => ({
              fileId,
              expiresOn: expiresOn || null,
              neverExpires,
            }),
          ),
          noFoodPermitReason: answers.reason.trim() || null,
          contentRightsConfirmed: answers.isConfirmed,
        },
      }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: verificationQuery.queryKey })
      onSaved('บันทึกข้อมูลเอกสารแล้ว')
    },
    onError: async (error) => {
      if (
        !(error instanceof ProblemDetailsError) ||
        !['submission_changed', 'submission_waiting'].includes(error.code)
      )
        return
      await client.invalidateQueries({ queryKey: verificationQuery.queryKey })
      const latest = client.getQueryData(verificationQuery.queryKey)?.inProgress
      if (latest?.status !== 'draft') return
      const latestNames = fileNames(latest)
      const merged = merge(
        answers,
        start,
        toAnswers(latest),
        (id) => latestNames.get(id) ?? 'เอกสาร',
      )
      setAnswers(merged.answers)
      setClashes(merged.clashes)
      setBase(latest)
    },
  })

  const setExpiry = (fileId: string, expiry: Expiry) =>
    setAnswers((all) => ({ ...all, expiries: { ...all.expiries, [fileId]: expiry } }))
  const submit = () => {
    const { length } = answers.reason.trim()
    const problem =
      length > 0 && (length < 10 || length > 1000) ? 'กรอกเหตุผล 10 ถึง 1,000 ตัวอักษร' : undefined
    setReasonError(problem)
    if (problem) reasonInput.current?.focus()
    else save.mutate()
  }

  return (
    <form
      ref={form}
      noValidate
      aria-label="แก้ไขข้อมูลเอกสาร"
      onSubmit={(event) => {
        event.preventDefault()
        submit()
      }}
    >
      <div className="max-w-2xl space-y-4 px-4 pt-1 pb-4">
        <ErrorAlert
          error={save.error}
          texts={{
            ...verificationErrors,
            submission_changed: 'แบบร่างถูกเปลี่ยนไปแล้ว สิ่งที่กรอกไว้ยังอยู่ ตรวจสอบแล้วบันทึกอีกครั้ง',
          }}
          hint={clashes.length > 0 ? `ค่าล่าสุดในระบบที่ต่างออกไป ${clashes.join(', ')}` : undefined}
        />
        {base.documents.length === 0 && <p>ยังไม่มีไฟล์ อัปโหลดไฟล์ก่อน แล้วจึงระบุวันหมดอายุ</p>}
        {base.documents.map(({ fileId }) => {
          const name = names.get(fileId) ?? ''
          const expiry = answers.expiries[fileId] ?? { expiresOn: '', neverExpires: false }
          return (
            <fieldset key={fileId} className="space-y-2">
              <legend className="font-semibold">{name}</legend>
              <Field label={`วันหมดอายุของ${name}`}>
                {(control) => (
                  <Input
                    {...control}
                    type="date"
                    className="sm:w-64"
                    value={expiry.expiresOn}
                    onChange={(event) =>
                      setExpiry(fileId, { expiresOn: event.target.value, neverExpires: false })
                    }
                  />
                )}
              </Field>
              <label className="flex items-center gap-2.5 py-1">
                <Checkbox
                  aria-label={`ไม่มีวันหมดอายุ – ${name}`}
                  checked={expiry.neverExpires}
                  onCheckedChange={(checked) =>
                    setExpiry(fileId, {
                      expiresOn: checked === true ? '' : expiry.expiresOn,
                      neverExpires: checked === true,
                    })
                  }
                />
                ไม่มีวันหมดอายุ
              </label>
            </fieldset>
          )
        })}
        {rules.includes('required_or_reason') && (
          <Field label="เหตุผลที่ไม่ต้องมีใบอนุญาตด้านอาหาร (หากไม่มีไฟล์)" error={reasonError}>
            {(control) => (
              <Textarea
                {...control}
                ref={reasonInput}
                value={answers.reason}
                onChange={(event) => setAnswers({ ...answers, reason: event.target.value })}
              />
            )}
          </Field>
        )}
        {rules.includes('confirmation') && (
          <label className="flex items-start gap-2.5">
            <Checkbox
              className="mt-0.5"
              checked={answers.isConfirmed}
              onCheckedChange={(checked) =>
                setAnswers({ ...answers, isConfirmed: checked === true })
              }
            />
            <span>ยืนยันว่าแบรนด์มีสิทธิ์ใช้ชื่อ โลโก้ และภาพที่ส่งให้ Coffee Collective</span>
          </label>
        )}
      </div>
      <FormActions note={isUnsaved ? 'มีการแก้ไขที่ยังไม่ได้บันทึก' : 'ยังไม่มีการแก้ไข'}>
        <Button variant="quiet" onClick={onCancel}>
          ยกเลิก
        </Button>
        <Button type="submit" loading={save.isPending}>
          บันทึก
        </Button>
      </FormActions>
    </form>
  )
}
