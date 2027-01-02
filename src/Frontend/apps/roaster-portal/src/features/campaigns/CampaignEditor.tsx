import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Send } from 'lucide-react'
import { useEffect, useEffectEvent, useRef, useState } from 'react'
import { api } from '../../shared/api'
import { SaveBar } from '../../shared/SaveBar'
import {
  findProblems,
  isSame,
  seasonOf,
  toContent,
  toCreation,
  toValues,
  type CampaignValues,
  type Field,
  type Problems,
} from './campaign-values'
import { CampaignFields } from './CampaignFields'
import { Decisions } from './Decisions'
import { campaignErrors, fieldErrors } from './labels'
import { PreviewPane } from './PreviewPane'
import { campaignsKey, keepCampaign, type Campaign, type CampaignOptions } from './queries'

/**
 * A request that can be changed, or a new one without `campaign`. `campaign` follows the server. The form keeps the
 * version that it started from until the person loads a newer one.
 */
export function CampaignEditor({
  campaign,
  options,
  onCreated,
  onSent,
  onFailed,
  focusTop,
}: {
  campaign?: Campaign
  options: CampaignOptions
  /** The first save gave the request its ID, and nothing in the form is unsaved. */
  onCreated: (id: string) => void
  onSent: () => void
  /** The form can be gone once the page has read the request again. */
  onFailed: (error: Error) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const [base, setBase] = useState(campaign)
  const [values, setValues] = useState(() => toValues(campaign))
  const [problems, setProblems] = useState<Problems>({})
  const [announcement, setAnnouncement] = useState('')
  const isDirty = !isSame(values, toValues(base))

  // A save without an answer can still have arrived. Then the newer version is this person's own.
  const isNewer = !!campaign && !!base && campaign.version > base.version
  if (isNewer && isSame(values, toValues(campaign))) setBase(campaign)
  const isStale = isNewer && !isSame(values, toValues(campaign))

  const guard = useOpenForm(focusTop)
  const { setIsUnsaved } = guard
  useEffect(() => setIsUnsaved(isDirty), [setIsUnsaved, isDirty])
  // Waits until the guard knows that nothing is unsaved, because it would hold back this navigation too.
  const createdId = !campaign && !isDirty && !guard.isUnsaved ? base?.id : undefined
  const tellCreated = useEffectEvent(onCreated)
  useEffect(() => {
    if (createdId) tellCreated(createdId)
  }, [createdId])

  const keep = async (next: Campaign) => {
    await keepCampaign(client, next)
    setBase(next)
    setValues(toValues(next))
  }
  const save = useMutation({
    mutationFn: async ({ isSending }: { isSending: boolean }) => {
      let saved = base
      if (!saved || isDirty) {
        const content = toContent(values)
        saved = saved
          ? await api.put('/api/v1/brand/campaigns/{id}', {
              path: { id: saved.id },
              body: { version: saved.version, ...content },
            })
          : await api.post('/api/v1/brand/campaigns', { body: toCreation(values) })
        // Kept at once, because sending can still be refused.
        await keep(saved)
      }
      if (!isSending) return
      const { id, version } = saved
      await keep(
        await api.post('/api/v1/brand/campaigns/{id}/send', { path: { id }, body: { version } }),
      )
    },
    onSuccess: (_, { isSending }) => {
      if (isSending) onSent()
      else setAnnouncement('บันทึกแล้ว')
    },
    onError: (error) => {
      showProblems(refusedFields(error))
      onFailed(error)
    },
    onSettled: () => {
      // Not awaited, because these reads try again for a while when the server has a problem.
      void client.invalidateQueries({ queryKey: campaignsKey })
    },
  })

  // The fields are disabled while the form is saved, and a disabled field loses focus.
  const form = useRef<HTMLFormElement>(null)
  const focusNext = useRef<(() => void) | undefined>(undefined)
  useEffect(() => {
    if (save.isPending) return
    focusNext.current?.()
    focusNext.current = undefined
  })
  const showProblems = (found: Problems) => {
    setProblems(found)
    if (Object.keys(found).length > 0)
      focusNext.current = () =>
        form.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }

  const submit = (isSending: boolean) => {
    if (save.isPending || isStale || !options.isOpen) return
    save.reset()
    const found = findProblems(values, base, options, isSending)
    showProblems(found)
    if (Object.keys(found).length > 0) {
      setAnnouncement(isSending ? 'ยังส่งไม่ได้ มีช่องที่ต้องแก้ก่อน' : 'ยังบันทึกไม่ได้ มีช่องที่ต้องแก้ก่อน')
      return
    }
    setAnnouncement('')
    if (!isSending && base && !isDirty) {
      setAnnouncement('บันทึกแล้ว')
      return
    }
    const before = document.activeElement
    focusNext.current = () => {
      if (before instanceof HTMLElement && before.isConnected) before.focus()
    }
    save.mutate({ isSending })
  }
  const change = (field: Field, next: CampaignValues) => {
    setValues(next)
    setAnnouncement('')
    setProblems((before) => ({
      ...before,
      [field]: undefined,
      // Which days are possible depends on the period.
      ...(field === 'days' && { firstDay: undefined }),
    }))
  }
  const load = () =>
    guard.leave(() => {
      save.reset()
      setBase(campaign)
      setValues(toValues(campaign))
      setProblems({})
      setAnnouncement('โหลดข้อมูลล่าสุดแล้ว')
      focusTop()
    })

  // The newest known one, because a season can change while the request stays the same.
  const season = seasonOf(values, campaign ?? base, options)
  const isFull = options.openCount >= options.openLimit
  const mayHaveArrived = !base && save.error instanceof ApiConnectionError
  return (
    <div className="grid items-start gap-5 lg:grid-cols-[22rem_minmax(0,1fr)] xl:grid-cols-[26rem_minmax(0,1fr)]">
      <div className="min-w-0 space-y-4">
        <Decisions items={base?.decisions ?? []} />
        {isFull && options.isOpen && (
          <p className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
            มีแคมเปญที่รอตรวจสอบหรืออนุมัติแล้วครบ {options.openLimit} รายการ บันทึกไว้ก่อนได้ แล้วส่งเมื่อรายการอื่นจบ
            ถูกนำกลับมา หรือยกเลิกแล้ว
          </p>
        )}
        <form
          ref={form}
          noValidate
          aria-label="คำขอแคมเปญ"
          onSubmit={(event) => {
            event.preventDefault()
            submit(false)
          }}
        >
          <p role="status" className="sr-only">
            {announcement}
          </p>
          <fieldset
            disabled={save.isPending}
            className="min-w-0 space-y-5 rounded-plate border bg-background p-4"
          >
            <CampaignFields
              campaign={base}
              values={values}
              problems={problems}
              options={options}
              season={season}
              onChange={change}
            />
          </fieldset>
          <div className="sticky bottom-0 z-10 space-y-2 bg-background py-3">
            {mayHaveArrived && (
              <p className="text-status-wait">คำขออาจบันทึกไปแล้ว ดูในรายการแคมเปญก่อนบันทึกอีกครั้ง</p>
            )}
            <SaveBar
              stale={isStale ? 'แคมเปญนี้ถูกแก้จากที่อื่น' : undefined}
              onLoad={load}
              error={save.error}
              texts={{ ...fieldErrors, ...campaignErrors }}
              note={
                !options.isOpen
                  ? 'ตอนนี้บันทึกและส่งไม่ได้'
                  : save.isPending
                    ? 'กำลังบันทึก'
                    : isDirty || !base
                      ? 'ยังไม่ได้บันทึก'
                      : 'บันทึกแล้ว ยังไม่ได้ส่ง'
              }
            >
              {/* Together on the next line when the note leaves no room. */}
              <div className="ml-auto flex gap-2">
                <Button
                  type="submit"
                  variant="quiet"
                  loading={save.isPending && !save.variables.isSending}
                  disabled={isStale || !options.isOpen}
                >
                  บันทึก
                </Button>
                <Button
                  loading={save.isPending && save.variables.isSending}
                  disabled={isStale || !options.isOpen}
                  onClick={() => submit(true)}
                >
                  <Send />
                  ส่งให้ตรวจสอบ
                </Button>
              </div>
            </SaveBar>
          </div>
        </form>
      </div>
      {values.type && <PreviewPane values={values} options={options} season={season} />}
      <ConfirmDialog {...guard.discard}>
        <p>สิ่งที่แก้ไขในคำขอนี้และยังไม่ได้บันทึกจะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

const fields: readonly Field[] = [
  'type',
  'seasonId',
  'productIds',
  'text',
  'imageId',
  'firstDay',
  'days',
]

function refusedFields(error: Error): Problems {
  if (!(error instanceof ProblemDetailsError)) return {}
  return Object.fromEntries(
    fields.flatMap((field) => {
      const code = error.fieldErrors[field]?.[0]?.code
      return code ? [[field, fieldErrors[code] ?? 'ตรวจสอบช่องนี้']] : []
    }),
  )
}
