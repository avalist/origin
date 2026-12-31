import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError, ProblemDetailsError, type components } from '@origin/api-client'
import { Button, FieldError, FormActions, Input, Panel, Select, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState, type ReactNode, type Ref } from 'react'
import { availabilitySchema, priceSchema } from './draft-values'
import { availabilities, availabilityState, fieldErrors, productErrors } from './labels'
import { revisionQuery, useLostProducts, type RevisionContent } from './queries'

export type Offers = components['schemas']['OffersReplacement']
type LiveVariant = RevisionContent['variants'][number]

const errors: Record<string, string> = {
  ...productErrors,
  listing_changed:
    'ราคา สถานะขาย หรือฉบับที่เผยแพร่ถูกเปลี่ยนจากที่อื่นแล้ว จึงยังไม่ได้บันทึก สิ่งที่กรอกไว้ยังอยู่ ตรวจกับค่าล่าสุดแล้วบันทึกอีกครั้ง',
  offers_invalid: 'ขนาดในหน้านี้ไม่ตรงกับฉบับที่เผยแพร่อยู่ โหลดหน้านี้ใหม่แล้วลองอีกครั้ง',
}

interface Edit {
  priceThb?: string
  availability?: string
}

const isPriceChanged = ({ priceThb }: Edit, { livePriceThb }: LiveVariant) =>
  priceThb !== undefined && (!priceThb.trim() || Number(priceThb) !== Number(livePriceThb))
const isAvailabilityChanged = ({ availability }: Edit, { liveAvailability }: LiveVariant) =>
  availability !== undefined && availability !== liveAvailability

/**
 * The live price and availability of the published version. Only what the person changed is kept here, by variant, so
 * the rest follows the server, also after someone else changed it or published a newer version.
 */
export function OffersPanel({
  productId,
  revisionId,
  headingRef,
  error,
  isBusy,
  isStale,
  isDraftDirty,
  onDirty,
  onSave,
}: {
  productId: string
  revisionId: string
  headingRef: Ref<HTMLHeadingElement>
  error: Error | null
  /** Something on the page is being saved. */
  isBusy: boolean
  /** The draft must be loaded again before anything can be saved. */
  isStale: boolean
  isDraftDirty: boolean
  onDirty: (isDirty: boolean) => void
  /** `onDone` is for when it worked. */
  onSave: (offers: Offers, onDone: () => void) => void
}) {
  const query = useQuery(revisionQuery(productId, revisionId))
  const content = useLostProducts(query.error) ? undefined : query.data
  const [edits, setEdits] = useState<Record<string, Edit>>({})
  /** Counts the attempts, because each one moves focus to the first mistake. */
  const [attempts, setAttempts] = useState(0)
  const element = useRef<HTMLFormElement>(null)
  useEffect(
    () => element.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(),
    [attempts],
  )

  const rows = (content?.variants ?? []).map((live, index) => {
    const edit = edits[live.id] ?? {}
    const priceThb = edit.priceThb ?? live.livePriceThb
    const availability = edit.availability ?? live.liveAvailability
    // The server names a row by its place in what was sent, which has the same order.
    const refused = (field: string) => {
      const code =
        error instanceof ProblemDetailsError
          ? error.fieldErrors[`variants[${index}].${field}`]?.[0]?.code
          : undefined
      return code && (fieldErrors[code] ?? 'ตรวจสอบช่องนี้')
    }
    return {
      live,
      priceThb,
      availability,
      isPriceChanged: isPriceChanged(edit, live),
      isAvailabilityChanged: isAvailabilityChanged(edit, live),
      priceError:
        (attempts > 0 && priceSchema.safeParse(priceThb).error?.issues[0]?.message) ||
        refused('priceThb'),
      availabilityError:
        (attempts > 0 && availabilitySchema.safeParse(availability).error?.issues[0]?.message) ||
        refused('availability'),
    }
  })
  const isDirty = rows.some((row) => row.isPriceChanged || row.isAvailabilityChanged)
  useEffect(() => {
    onDirty(isDirty)
    return () => onDirty(false)
  }, [onDirty, isDirty])

  const change = (id: string, edit: Edit) =>
    setEdits((before) => ({ ...before, [id]: { ...before[id], ...edit } }))
  const save = () => {
    if (!content || !isDirty || isBusy || isStale) return
    const isValid = rows.every(
      ({ priceThb, availability }) =>
        priceSchema.safeParse(priceThb).success &&
        availabilitySchema.safeParse(availability).success,
    )
    if (!isValid) {
      setAttempts(attempts + 1)
      return
    }
    onSave(
      {
        offersVersion: content.offersVersion,
        variants: rows.map(({ live, priceThb, availability }) => ({
          id: live.id,
          priceThb: priceThb.trim(),
          availability,
        })),
      },
      () => {
        setEdits({})
        setAttempts(0)
      },
    )
  }

  const labels = new Map(content?.terms.map((term) => [term.id, term.label]))
  const label = (id: string | null) => (id && labels.get(id)) || '–'

  return (
    <Panel flush title="ราคาและสถานะขายที่แสดงอยู่" headingRef={headingRef}>
      <div className="space-y-3 px-4 pt-1 pb-3">
        <p>
          เปลี่ยนแล้วมีผลทันทีโดยไม่ต้องเผยแพร่ใหม่ และแบบร่างที่ยังใช้ค่าเดิมจะเปลี่ยนตาม
          ข้อมูลอื่นต้องแก้แบบร่างแล้วเผยแพร่ฉบับใหม่
        </p>
        <LoadState
          query={{ ...query, data: content }}
          loading="กำลังโหลดราคาที่แสดงอยู่"
          texts={errors}
        />
        <ErrorAlert
          error={error}
          texts={errors}
          hint={
            error instanceof ApiConnectionError ? 'รายการอาจสำเร็จแล้ว ดูค่าล่าสุดก่อนลองอีกครั้ง' : undefined
          }
        />
      </div>
      {content && (
        <form
          ref={element}
          noValidate
          aria-label="เปลี่ยนราคาและสถานะขายที่แสดงอยู่"
          onSubmit={(event) => {
            event.preventDefault()
            save()
          }}
        >
          <fieldset disabled={isBusy} className="min-w-0">
            <Table
              label="ราคาและสถานะขายที่แสดงอยู่"
              columns={['น้ำหนัก', 'รูปแบบ', 'ระดับการบด', 'ราคา (บาท)', 'สถานะขาย']}
            >
              <Table.Body>
                {rows.map(({ live, ...row }) => {
                  const grams = `${live.grams.toLocaleString('en-US')} กรัม`
                  const name = [grams, label(live.format), live.grind && label(live.grind)]
                    .filter(Boolean)
                    .join(' ')
                  return (
                    <Table.Row key={live.id}>
                      <Table.Head>{grams}</Table.Head>
                      <Table.Cell>{label(live.format)}</Table.Cell>
                      <Table.Cell>{label(live.grind)}</Table.Cell>
                      <Table.Cell>
                        <Changeable
                          error={row.priceError}
                          now={row.isPriceChanged ? `${live.livePriceThb} บาท` : undefined}
                        >
                          {(control) => (
                            <span className="flex items-center gap-2">
                              <Input
                                {...control}
                                aria-label={`ราคา (บาท) – ${name}`}
                                inputMode="decimal"
                                autoComplete="off"
                                className="w-28"
                                value={row.priceThb}
                                onChange={(event) =>
                                  change(live.id, { priceThb: event.target.value })
                                }
                              />
                              บาท
                            </span>
                          )}
                        </Changeable>
                      </Table.Cell>
                      <Table.Cell>
                        <Changeable
                          error={row.availabilityError}
                          now={
                            row.isAvailabilityChanged
                              ? availabilityState(live.liveAvailability).name
                              : undefined
                          }
                        >
                          {(control) => (
                            <Select
                              {...control}
                              aria-label={`สถานะขาย – ${name}`}
                              value={row.availability}
                              onChange={(event) =>
                                change(live.id, { availability: event.target.value })
                              }
                            >
                              {availabilities.map((code) => (
                                <option key={code} value={code}>
                                  {availabilityState(code).name}
                                </option>
                              ))}
                            </Select>
                          )}
                        </Changeable>
                      </Table.Cell>
                    </Table.Row>
                  )
                })}
              </Table.Body>
            </Table>
          </fieldset>
          <FormActions
            note={
              isStale
                ? 'แบบร่างในระบบใหม่กว่าที่เปิดอยู่ โหลดข้อมูลล่าสุดของแบบร่างก่อน จึงจะบันทึกได้'
                : !isDirty
                  ? 'ยังไม่มีการแก้ไข'
                  : isDraftDirty
                    ? 'ยังไม่ได้บันทึก สิ่งที่แก้ไขในแบบร่างจะถูกบันทึกก่อน'
                    : 'มีการแก้ไขที่ยังไม่ได้บันทึก'
            }
          >
            <Button type="submit" loading={isBusy} disabled={!isDirty || isStale}>
              บันทึกและแสดงทันที
            </Button>
          </FormActions>
        </form>
      )}
    </Panel>
  )
}

/** A control in a cell, what is live now if that is something else, and what is wrong with it. */
function Changeable({
  now,
  error,
  children,
}: {
  now?: string
  error?: string
  children: (control: {
    'aria-invalid': true | undefined
    'aria-describedby': string | undefined
  }) => ReactNode
}) {
  const id = useId()
  const described = [now && `${id}-now`, error && `${id}-error`].filter(Boolean).join(' ')
  return (
    <div className="space-y-1 py-1">
      {children({
        'aria-invalid': error ? true : undefined,
        'aria-describedby': described || undefined,
      })}
      {now && (
        <p id={`${id}-now`} className="text-sm text-muted-foreground">
          ตอนนี้ {now}
        </p>
      )}
      {error && <FieldError id={`${id}-error`}>{error}</FieldError>}
    </div>
  )
}
