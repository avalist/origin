import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Field, Input, Panel } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Send } from 'lucide-react'
import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { teamQuery } from './queries'
import { RightsChoices } from './RightsChoices'

const schema = z.object({
  email: z.string().trim().min(1, 'กรุณากรอกอีเมล').max(254, 'อีเมลยาวเกินไป'),
  rights: z.array(z.string()),
})

/** Stays open after an invitation, because an owner often invites several people. */
export function InviteForm({
  onInvited,
  onClose,
}: {
  onInvited: (message: string) => void
  onClose: () => void
}) {
  const client = useQueryClient()
  const { register, control, handleSubmit, reset, setFocus, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', rights: [] as string[] },
  })
  useEffect(() => setFocus('email'), [setFocus])
  const invite = useMutation({
    mutationFn: (body: z.infer<typeof schema>) =>
      api.post('/api/v1/brand/team/invitations', { body }),
    onSuccess: (_, { email }) => {
      reset()
      setFocus('email')
      onInvited(`บันทึกคำเชิญถึง ${email} แล้ว`)
    },
    // Without an answer the invitation may have been saved, so the list is read again either way.
    onSettled: () => client.invalidateQueries({ queryKey: teamQuery.queryKey }),
  })

  return (
    <Panel title="เชิญทีมงาน">
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => invite.mutate(values))(event)}
      >
        <ErrorAlert error={invite.error} />
        <Field label="อีเมลของทีมงาน" error={formState.errors.email?.message}>
          {(control) => (
            <Input {...control} {...register('email')} type="email" autoComplete="off" />
          )}
        </Field>
        <Controller
          control={control}
          name="rights"
          render={({ field }) => <RightsChoices field={field} />}
        />
        <div className="flex flex-wrap gap-2">
          <Button type="submit" loading={invite.isPending}>
            <Send />
            ส่งคำเชิญ
          </Button>
          <Button variant="quiet" onClick={onClose}>
            ปิด
          </Button>
        </div>
      </form>
    </Panel>
  )
}
