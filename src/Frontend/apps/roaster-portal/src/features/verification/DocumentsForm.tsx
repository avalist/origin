import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, Checkbox, FormActions } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { api } from '../../shared/api'
import { verificationErrors } from './labels'
import { verificationQuery, type Submission } from './queries'

/** The confirmation of content rights, the only thing about documents that is required. */
export function DocumentsForm({
  draft,
  onUnsaved,
  onSaved,
  onCancel,
}: {
  draft: Submission
  onUnsaved: (isUnsaved: boolean) => void
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const box = useRef<HTMLButtonElement>(null)
  // What the owner started from. A newer change, such as from another tab, must not be overwritten unseen.
  const [base, setBase] = useState(draft)
  const [isConfirmed, setIsConfirmed] = useState(draft.contentRightsConfirmed)
  const isUnsaved = isConfirmed !== base.contentRightsConfirmed

  useEffect(() => box.current?.focus(), [])
  useEffect(() => onUnsaved(isUnsaved), [onUnsaved, isUnsaved])
  useEffect(() => () => onUnsaved(false), [onUnsaved])

  const save = useMutation({
    mutationFn: () =>
      api.put('/api/v1/brand/verification/draft/documents', {
        body: { version: base.version, contentRightsConfirmed: isConfirmed },
      }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: verificationQuery.queryKey })
      onSaved('บันทึกคำยืนยันสิทธิ์แล้ว')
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
      // An answer that was not touched follows the newer one.
      if (!isUnsaved) setIsConfirmed(latest.contentRightsConfirmed)
      setBase(latest)
    },
  })

  return (
    <form
      noValidate
      aria-label="แก้ไขคำยืนยันสิทธิ์"
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
    >
      <div className="max-w-2xl space-y-4 px-4 pt-1 pb-4">
        <ErrorAlert
          error={save.error}
          texts={{
            ...verificationErrors,
            submission_changed: 'แบบร่างถูกเปลี่ยนไปแล้ว สิ่งที่กรอกไว้ยังอยู่ ตรวจสอบแล้วบันทึกอีกครั้ง',
          }}
        />
        <label className="flex items-start gap-2.5">
          <Checkbox
            ref={box}
            className="mt-0.5"
            checked={isConfirmed}
            onCheckedChange={(checked) => setIsConfirmed(checked === true)}
          />
          <span>ยืนยันว่าแบรนด์มีสิทธิ์ใช้ชื่อ โลโก้ และภาพที่ส่งให้ Coffee Collective</span>
        </label>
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
