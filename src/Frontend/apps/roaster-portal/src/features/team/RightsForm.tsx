import { ErrorAlert } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button } from '@origin/ui'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { api } from '../../shared/api'
import { teamQuery, type Member } from './queries'
import { RightsChoices } from './RightsChoices'

export function RightsForm({
  member,
  onSaved,
  onCancel,
}: {
  member: Member
  onSaved: (message: string) => void
  onCancel: () => void
}) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  // The version the owner saw, so that a newer change is not overwritten unseen.
  const [version, setVersion] = useState(member.version)
  const { register, handleSubmit, reset } = useForm({ defaultValues: { rights: member.rights } })

  const save = useMutation({
    mutationFn: ({ rights }: { rights: string[] }) =>
      api.put('/api/v1/brand/team/members/{id}/rights', {
        path: { id: member.id },
        body: { rights, version },
      }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: teamQuery.queryKey })
      onSaved(`บันทึกสิทธิ์ของ ${member.email} แล้ว`)
    },
    onError: async (error) => {
      await client.invalidateQueries({ queryKey: teamQuery.queryKey })
      if (!(error instanceof ProblemDetailsError && error.code === 'member_changed')) return
      const latest = client
        .getQueryData(teamQuery.queryKey)
        ?.members.find(({ id }) => id === member.id)
      if (!latest) return
      setVersion(latest.version)
      reset({ rights: latest.rights })
    },
  })

  return (
    <form
      noValidate
      aria-label={`สิทธิ์ของ ${member.email}`}
      className="space-y-3 rounded-plate border border-input bg-background p-4"
      onSubmit={(event) => void handleSubmit((values) => save.mutate(values))(event)}
    >
      <h3 ref={heading} tabIndex={-1} className="font-semibold break-all">
        สิทธิ์ของ {member.email}
      </h3>
      <ErrorAlert error={save.error} />
      <RightsChoices {...register('rights')} />
      <div className="flex flex-wrap gap-2">
        <Button type="submit" loading={save.isPending}>
          บันทึกสิทธิ์
        </Button>
        <Button
          variant="quiet"
          onClick={(event) => {
            // This button goes away, so focus returns to the row it belongs to.
            event.currentTarget.closest('tbody')?.focus()
            onCancel()
          }}
        >
          ยกเลิก
        </Button>
      </div>
    </form>
  )
}
