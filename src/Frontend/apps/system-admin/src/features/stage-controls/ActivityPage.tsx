import { Button, ConfirmDialog, PageHeader, Panel, Table } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Fragment, useEffect, useRef, useState, type ReactNode, type Ref } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'
import { z } from 'zod'
import { LoadState } from '../../shared/LoadState'
import { SectionNav } from '../../shared/Section'
import { useOpenForm } from '../../shared/use-open-form'
import { BrandPicker } from './BrandPicker'
import type { Action } from './change-schema'
import { ChangeForm } from './ChangeForm'
import { targetOf } from './decision'
import { History } from './History'
import { activityName, formatDate, statusName } from './labels'
import { controlsQuery, useBrandOptions, type ActivityControl, type Controls } from './queries'
import { RecoveryHold } from './RecoveryHold'
import { TargetActions, TargetRecord } from './TargetRecord'
import { TargetStatus } from './TargetStatus'

export function ActivityPage() {
  const { activity = '' } = useParams()
  return <Activity key={activity} code={activity} />
}

function Activity({ code }: { code: string }) {
  const controls = useQuery(controlsQuery)
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  const { data } = controls
  const control = data?.activities.find((item) => item.activity === code)
  const [params] = useSearchParams()
  const opensBrand = params.has('brand')
  useEffect(() => {
    // A link to one brand puts focus there instead.
    if (!opensBrand) heading.current?.focus()
    // Only on arrival.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  return (
    <div className="space-y-4">
      <title>{`${activityName(code)} | Coffee Collective`}</title>
      <PageHeader
        title={activityName(code)}
        headingRef={heading}
        notice={notice}
        back={
          <Link to="/stage-controls" className="underline underline-offset-4">
            กิจกรรมทั้งหมด
          </Link>
        }
      />
      <LoadState query={controls} loading="กำลังโหลดสถานะกิจกรรม" />
      {data && !control && <p>ไม่พบกิจกรรมนี้</p>}
      {data && control && (
        <>
          <RecoveryHold hold={data.recoveryHold} />
          <Parts control={control} settings={data} onNotice={setNotice} />
        </>
      )}
    </div>
  )
}

/** The form that is open. Without a brand it is for the whole activity. */
interface OpenForm {
  action: Action
  brandId: string | null
}

function Parts({
  control,
  settings,
  onNotice,
}: {
  control: ActivityControl
  settings: Controls
  onNotice: (message: string) => void
}) {
  // Which brand is open is kept in the address, so that a reload or a link opens the same one.
  const [params, setParams] = useSearchParams()
  const asked = params.get('brand')?.toLowerCase() ?? ''
  const brandId = control.hasBrandScope && z.guid().safeParse(asked).success ? asked : null
  const wholeHeading = useRef<HTMLHeadingElement>(null)
  const brandHeading = useRef<HTMLHeadingElement>(null)
  const form = useOpenForm((opened: OpenForm) =>
    (opened.brandId === null ? wholeHeading : brandHeading).current?.focus(),
  )
  const { editing, isUnsaved } = form
  const isEditingWhole = editing?.brandId === null
  const open = (action: Action, brand: string | null) => {
    onNotice('')
    form.open({ action, brandId: brand })
  }
  const showBrand = (id: string | null) =>
    form.leave(() => setParams(id ? { brand: id } : {}, { replace: true }))
  const formProps = {
    control,
    settings,
    onUnsaved: form.setIsUnsaved,
    onCancel: () => form.open(),
    onSaved: (message: string) => {
      form.close()
      onNotice(message)
    },
  }

  const parts = [
    {
      id: 'approval',
      name: 'สถานะและการอนุมัติ',
      summary: statusName(control.status),
      isUnsaved: isUnsaved && isEditingWhole,
    },
    ...(control.hasBrandScope
      ? [
          {
            id: 'brands',
            name: 'แบรนด์ในกิจกรรม',
            summary: control.brands.length
              ? `กำหนดแยก ${control.brands.length} แบรนด์`
              : 'ใช้ตามทั้งกิจกรรม',
            isUnsaved: isUnsaved && !isEditingWhole,
          },
        ]
      : []),
    { id: 'history', name: 'ประวัติ', summary: 'การเปลี่ยนแปลงทั้งหมด' },
  ]

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={parts} />
      <div className="min-w-0 space-y-4">
        <div id="approval" className="scroll-mt-5">
          <Panel
            flush
            title="สถานะและการอนุมัติ"
            headingRef={wholeHeading}
            aside={<TargetStatus status={control.status} />}
          >
            <TargetRecord target={control} settings={settings} empty="ยังไม่มีการอนุมัติ" />
            {isEditingWhole ? (
              <ChangeForm key={editing.action} action={editing.action} {...formProps} />
            ) : (
              <TargetActions
                target={control}
                name={activityName(control.activity)}
                onOpen={(action) => open(action, null)}
              />
            )}
          </Panel>
        </div>

        {control.hasBrandScope && (
          <div id="brands" className="scroll-mt-5">
            <Brands
              control={control}
              settings={settings}
              brandId={brandId}
              headingRef={brandHeading}
              onShow={showBrand}
              onOpen={open}
              renderForm={(brand) =>
                editing?.brandId === brand.id && (
                  <ChangeForm
                    key={editing.action}
                    action={editing.action}
                    brand={brand}
                    {...formProps}
                  />
                )
              }
            />
          </div>
        )}

        <div id="history" className="scroll-mt-5">
          <History
            activity={control.activity}
            brandNames={new Map(control.brands.map((item) => [item.brandId, item.brandName]))}
          />
        </div>
      </div>

      <ConfirmDialog {...form.discard}>
        <p>สิ่งที่กรอกใน{isEditingWhole ? 'สถานะและการอนุมัติ' : 'แบรนด์ในกิจกรรม'}จะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

/** Brands with a record of their own, and one chosen brand that may not have one yet. */
function Brands({
  control,
  settings,
  brandId,
  headingRef,
  onShow,
  onOpen,
  renderForm,
}: {
  control: ActivityControl
  settings: Controls
  brandId: string | null
  headingRef: Ref<HTMLHeadingElement>
  onShow: (brandId: string | null) => void
  onOpen: (action: Action, brandId: string) => void
  renderForm: (brand: { id: string; name: string }) => ReactNode
}) {
  const [isPicking, setIsPicking] = useState(false)
  const isUnrecorded = !!brandId && !control.brands.some((brand) => brand.brandId === brandId)
  // Only a brand without a record has to be named from the list of brands.
  const options = useBrandOptions(isUnrecorded)
  const optionName = options.data?.pages
    .flatMap((page) => page.items)
    .find(({ id }) => id === brandId)?.name
  const rows = [
    ...control.brands.map((brand) => ({
      id: brand.brandId,
      name: brand.brandName ?? brand.brandId,
      status: brand.status,
      hasRecord: true,
    })),
    // Such a brand follows the activity.
    ...(isUnrecorded
      ? [{ id: brandId, name: optionName ?? brandId, status: control.status, hasRecord: false }]
      : []),
  ]

  return (
    <Panel
      flush
      title="แบรนด์ในกิจกรรม"
      aside={
        !isPicking && (
          <Button variant="quiet" size="small" onClick={() => setIsPicking(true)}>
            เลือกแบรนด์
          </Button>
        )
      }
    >
      <p className="px-4 pt-1 pb-4 text-muted-foreground">
        แบรนด์ที่ไม่อยู่ในตารางใช้สถานะของทั้งกิจกรรม การอนุมัติเฉพาะแบรนด์มีผลแม้ทั้งกิจกรรมยังไม่ได้รับอนุมัติ
        หากต้องการหยุดแบรนด์เดียว ให้ใช้หยุดชั่วคราว
      </p>
      {isPicking && (
        <BrandPicker
          onCancel={() => setIsPicking(false)}
          onPick={(id) => {
            setIsPicking(false)
            onShow(id)
          }}
        />
      )}
      {rows.length > 0 && (
        <Table label="แบรนด์ในกิจกรรม" columns={['แบรนด์', 'สถานะ', 'กำหนดจาก', 'วันสุดท้ายที่มีผล']}>
          <Table.Body>
            {rows.map((row) => {
              const isOpen = row.id === brandId
              const target = targetOf(control, row.id)
              return (
                <Fragment key={row.id}>
                  <Table.Row className={isOpen ? 'bg-card' : 'hover:bg-card/60'}>
                    <Table.Head>
                      <button
                        type="button"
                        aria-expanded={isOpen}
                        onClick={() => onShow(isOpen ? null : row.id)}
                        className="text-left underline decoration-input underline-offset-4 wrap-anywhere after:absolute after:inset-0"
                      >
                        {row.name}
                      </button>
                    </Table.Head>
                    <Table.Cell>
                      <TargetStatus status={row.status} />
                    </Table.Cell>
                    <Table.Cell className="text-muted-foreground">
                      {row.hasRecord ? 'กิจกรรมและแบรนด์นี้' : 'ทั้งกิจกรรม'}
                    </Table.Cell>
                    <Table.Cell className="text-muted-foreground">
                      {target.approval &&
                        !target.approval.revokedAt &&
                        (target.approval.endsOn ? formatDate(target.approval.endsOn) : 'ไม่กำหนด')}
                    </Table.Cell>
                  </Table.Row>
                  {isOpen && (
                    <Table.Extra columns={4}>
                      <div className="mb-2 overflow-clip rounded-thumb border bg-background">
                        <BrandHeading ref={headingRef} name={row.name} id={row.id} />
                        <TargetRecord
                          target={target}
                          settings={settings}
                          empty="ยังไม่มีการอนุมัติหรือการหยุดเฉพาะแบรนด์นี้"
                        />
                        {renderForm(row) || (
                          <TargetActions
                            target={target}
                            name={`${activityName(control.activity)} แบรนด์ ${row.name}`}
                            onOpen={(action) => onOpen(action, row.id)}
                          />
                        )}
                      </div>
                    </Table.Extra>
                  )}
                </Fragment>
              )
            })}
          </Table.Body>
        </Table>
      )}
    </Panel>
  )
}

/** Takes focus when its brand is opened, also by a link from another page. */
function BrandHeading({
  ref,
  name,
  id,
}: {
  ref: Ref<HTMLHeadingElement>
  name: string
  id: string
}) {
  const own = useRef<HTMLDivElement>(null)
  useEffect(() => own.current?.querySelector('h3')?.focus(), [])
  return (
    <div ref={own} className="flex flex-wrap items-baseline justify-between gap-x-4 px-4 py-3">
      <h3 ref={ref} tabIndex={-1} className="scroll-mt-20 font-semibold wrap-anywhere">
        เฉพาะแบรนด์ {name}
      </h3>
      <Link to={`/brands/${id}`} className="text-sm underline underline-offset-4">
        ดูข้อมูลแบรนด์
      </Link>
    </div>
  )
}
