import { ErrorAlert } from '@origin/account'
import { zodResolver } from '@hookform/resolvers/zod'
import { Button, Card, Field, Input } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { api } from '../../shared/api'
import { teamQuery } from './queries'
import { RightsChoices } from './RightsChoices'

const schema = z.object({
  email: z.string().trim().min(1, 'กรุณากรอกอีเมล').max(254, 'อีเมลยาวเกินไป'),
  rights: z.array(z.string()),
})

export function InviteForm({ onInvited }: { onInvited: (message: string) => void }) {
  const client = useQueryClient()
  const { register, handleSubmit, reset, formState } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { email: '', rights: [] as string[] },
  })
  const invite = useMutation({
    mutationFn: (body: z.infer<typeof schema>) =>
      api.post('/api/v1/brand/team/invitations', { body }),
    onSuccess: (_, { email }) => {
      reset()
      onInvited(`บันทึกคำเชิญถึง ${email} แล้ว`)
    },
    // Without an answer the invitation may have been saved, so the list is read again either way.
    onSettled: () => client.invalidateQueries({ queryKey: teamQuery.queryKey }),
  })

  return (
    <Card aria-labelledby="invite-heading">
      <form
        noValidate
        className="space-y-4"
        onSubmit={(event) => void handleSubmit((values) => invite.mutate(values))(event)}
      >
        <h2 id="invite-heading">เชิญทีมงาน</h2>
        <ErrorAlert error={invite.error} />
        <Field label="อีเมลของทีมงาน" error={formState.errors.email?.message}>
          {(control) => (
            <Input {...control} {...register('email')} type="email" autoComplete="off" />
          )}
        </Field>
        <RightsChoices {...register('rights')} />
        <Button type="submit" loading={invite.isPending}>
          ส่งคำเชิญ
        </Button>
      </form>
    </Card>
  )
}
