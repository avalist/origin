import { zodResolver } from '@hookform/resolvers/zod'
import { ErrorAlert } from '@origin/account'
import { ApiConnectionError } from '@origin/api-client'
import { Button, ConfirmDialog, Field, FormActions, Input, Textarea } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { api } from '../../shared/api'
import { seasonDays, seasonQuery, type Season } from '../../shared/season'
import { formatDate, today } from '../../shared/time'
import { fieldRules, seasonErrors } from './labels'
import { keepSeason, seasonsQuery } from './queries'
import {
  addDays,
  countDays,
  hasOtherDays,
  hasSameContent,
  refusedFields,
  schemaFor,
  toContent,
  toValues,
  withFixedDays,
  type SeasonValues,
} from './season-values'

/** `season` follows the server. The form keeps the content it started from until the operator loads a newer one. */
export function SeasonForm({
  season,
  onUnsaved,
  onSubmit,
  onSaved,
  focusTop,
}: {
  /** Absent before the first save. */
  season?: Season
  onUnsaved?: (isUnsaved: boolean) => void
  /** Before each try, so that the result of an earlier one can leave the page. */
  onSubmit?: () => void
  onSaved: (season: Season) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const [base, setBase] = useState(season)
  const [asking, setAsking] = useState<'load' | 'move'>()
  const form = useForm<SeasonValues>({
    resolver: zodResolver(schemaFor(season)),
    defaultValues: toValues(season),
  })
  const { errors, isDirty } = form.formState
  const guard = useOpenForm(focusTop)
  const { setIsUnsaved } = guard
  useEffect(() => {
    setIsUnsaved(isDirty)
    onUnsaved?.(isDirty)
  }, [setIsUnsaved, onUnsaved, isDirty])
  const values = useWatch({ control: form.control }) as SeasonValues

  const save = useMutation({
    mutationFn: (typed: SeasonValues) => {
      const body = toContent(withFixedDays(typed, season))
      return season
        ? api.put('/api/v1/admin/seasons/{id}', {
            path: { id: season.id },
            body: { ...body, version: season.version },
          })
        : api.post('/api/v1/admin/seasons', { body })
    },
    onSuccess: async (saved) => {
      await keepSeason(client, saved)
      setBase(saved)
      form.reset(toValues(saved))
      onSaved(saved)
    },
    onError: async (error) => {
      refusedFields(error).forEach((field, index) =>
        form.setError(field, { message: fieldRules[field] }, { shouldFocus: index === 0 }),
      )
      // Someone else may have changed it first, or this was saved although no answer arrived.
      if (season) await client.invalidateQueries({ queryKey: seasonQuery(season.id).queryKey })
    },
    onSettled: () => {
      setAsking(undefined)
      void client.invalidateQueries({ queryKey: seasonsQuery.queryKey })
    },
  })
  // While saving, newer content is this form's own.
  const isStale = !save.isPending && !!season && !!base && !hasSameContent(season, base)

  const load = () => {
    form.reset(toValues(season))
    save.reset()
    setBase(season)
    setAsking(undefined)
  }
  const submit = form.handleSubmit((typed) => {
    if (isStale || save.isPending) return
    const moves = season && hasOtherDays(withFixedDays(typed, season), season)
    if (moves && season.waitingCount > 0) {
      save.reset()
      setAsking('move')
    } else save.mutate(typed)
  })

  const textLength = values.text.trim().length
  const length = countDays(values)
  return (
    <>
      <form
        noValidate
        aria-label="ข้อมูลเทศกาล"
        onSubmit={(event) => {
          onSubmit?.()
          void submit(event)
        }}
      >
        <div className="max-w-2xl space-y-4 px-4 pt-1 pb-4">
          <ErrorAlert
            error={save.error}
            texts={seasonErrors}
            hint={
              save.error instanceof ApiConnectionError
                ? season
                  ? 'อาจบันทึกไปแล้ว ดูข้อมูลล่าสุดก่อนลองอีกครั้ง'
                  : 'อาจสร้างไปแล้ว ดูในรายการเทศกาลก่อนบันทึกอีกครั้ง'
                : undefined
            }
          />
          {isStale && (
            <div
              role="status"
              className="space-y-2 rounded-thumb bg-status-wait-bg px-3 py-2 wrap-anywhere text-status-wait"
            >
              <p>
                เทศกาลนี้ถูกแก้จากที่อื่น ข้อมูลล่าสุด: {season.name}, {seasonDays(season)}, รับคำขอถึง{' '}
                {formatDate(season.lastRequestDay)}, {season.productLimit} สินค้า
              </p>
              <p>{season.text}</p>
              <p>โหลดค่าล่าสุดก่อน จึงจะบันทึกได้</p>
            </div>
          )}
          <Field label="ชื่อเทศกาล" error={errors.name?.message}>
            {(control) => <Input {...control} {...form.register('name')} autoComplete="off" />}
          </Field>
          <div className="space-y-1">
            <Field label="ข้อความแนะนำ" error={errors.text?.message}>
              {(control) => (
                <Textarea
                  {...control}
                  {...form.register('text', {
                    // The home page shows one paragraph.
                    onChange: (event: { target: HTMLTextAreaElement }) => {
                      const { value } = event.target
                      const line = value.replace(/[\r\n\u2028\u2029]+/g, ' ')
                      if (line !== value) form.setValue('text', line, { shouldDirty: true })
                    },
                  })}
                  rows={4}
                />
              )}
            </Field>
            <p
              className={`text-sm ${textLength > 200 ? 'text-status-stop' : 'text-muted-foreground'}`}
            >
              {textLength} จาก 200 ตัวอักษร อย่างน้อย 20
            </p>
          </div>
          {season?.areDaysFixed ? (
            <div>
              <p className="font-medium">ช่วงวัน</p>
              <p>
                {seasonDays(season)} ({countDays(season)} วัน)
              </p>
              <p className="text-sm text-muted-foreground">
                เปลี่ยนวันไม่ได้แล้ว เพราะเคยมีสินค้าได้รับอนุมัติในเทศกาลนี้
              </p>
            </div>
          ) : (
            <div className="space-y-1">
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label="วันแรก" error={errors.firstDay?.message}>
                  {(control) => (
                    <Input
                      {...control}
                      {...form.register('firstDay')}
                      type="date"
                      min={addDays(today(), 1)}
                      max={addDays(today(), 365)}
                    />
                  )}
                </Field>
                <Field label="วันสุดท้าย" error={errors.lastDay?.message}>
                  {(control) => (
                    <Input
                      {...control}
                      {...form.register('lastDay')}
                      type="date"
                      min={addDays(values.firstDay, 6)}
                      max={addDays(values.firstDay, 30)}
                    />
                  )}
                </Field>
              </div>
              <p className="text-sm text-muted-foreground">
                {length > 0 ? `รวม ${length} วัน ` : ''}นานได้ 7 ถึง 31 วัน และห้ามมีวันซ้ำกับเทศกาลอื่น
              </p>
            </div>
          )}
          <div className="space-y-1">
            <Field label="วันสุดท้ายที่รับคำขอ" error={errors.lastRequestDay?.message}>
              {(control) => (
                <Input
                  {...control}
                  {...form.register('lastRequestDay')}
                  type="date"
                  min={today()}
                  max={(season?.areDaysFixed ? season.lastDay : values.lastDay) || undefined}
                />
              )}
            </Field>
            <p className="text-sm text-muted-foreground">อยู่ในช่วงเทศกาลได้ ตามเวลาไทย</p>
          </div>
          <div className="space-y-1">
            <Field label="จำนวนสินค้าที่อนุมัติได้" error={errors.productLimit?.message}>
              {(control) => (
                <Input
                  {...control}
                  {...form.register('productLimit')}
                  type="number"
                  inputMode="numeric"
                  min={Math.max(1, season?.approvedCount ?? 1)}
                  max={10}
                />
              )}
            </Field>
            <p className="text-sm text-muted-foreground">
              1 ถึง 10 สินค้า
              {season && season.approvedCount > 0 && ` ตอนนี้อนุมัติแล้ว ${season.approvedCount}`}
            </p>
          </div>
        </div>
        <FormActions note={isDirty ? 'ยังไม่ได้บันทึก' : ''}>
          {isStale ? (
            <Button key="load" onClick={() => (isDirty ? setAsking('load') : load())}>
              โหลดค่าล่าสุด
            </Button>
          ) : (
            <Button key="save" type="submit" loading={save.isPending}>
              บันทึก
            </Button>
          )}
        </FormActions>
      </form>
      <ConfirmDialog
        // It asked about content that is no longer the latest, and confirming would replace what is.
        open={asking === 'move' && !isStale}
        title="เปลี่ยนวันของเทศกาลใช่ไหม"
        action="ยืนยันเปลี่ยนวัน"
        cancel="กลับไปแก้ไข"
        loading={save.isPending}
        onCancel={() => setAsking(undefined)}
        onConfirm={() => save.mutate(form.getValues())}
        onClosed={focusTop}
      >
        <p>
          มี {season?.waitingCount} คำขอรอตรวจสอบอยู่ คำขอเหล่านี้จะรอต่อโดยใช้วันใหม่ แบรนด์เห็นวันใหม่ในคำขอ
          แต่ไม่ได้รับอีเมล
        </p>
      </ConfirmDialog>
      <ConfirmDialog
        open={asking === 'load'}
        title="แทนที่สิ่งที่กรอกด้วยค่าล่าสุดใช่ไหม"
        action="แทนที่ด้วยค่าล่าสุด"
        cancel="กลับไปแก้ไขต่อ"
        onCancel={() => setAsking(undefined)}
        onConfirm={load}
        onClosed={() => form.setFocus('name')}
      >
        <p>สิ่งที่กรอกไว้และยังไม่ได้บันทึกจะหายไป</p>
      </ConfirmDialog>
      <ConfirmDialog {...guard.discard}>
        <p>สิ่งที่กรอกในแบบฟอร์มจะหายไป</p>
      </ConfirmDialog>
    </>
  )
}
