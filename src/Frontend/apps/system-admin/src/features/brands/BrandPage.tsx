import { ErrorAlert } from '@origin/account'
import {
  Button,
  buttonVariants,
  ConfirmDialog,
  Facts,
  PageHeader,
  Panel,
  SectionNav,
  Spinner,
  Status,
} from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Pencil, ScrollText, UserPlus } from 'lucide-react'
import { useRef, useState, type ReactNode } from 'react'
import { Link, useParams } from 'react-router'
import { useOpenForm } from '@origin/ui/use-open-form'
import type { EnforcementPart } from '../../shared/form-part'
import { BrandFacts, EditBrand } from './BrandDetails'
import { InviteOwnerForm } from './InviteOwnerForm'
import { categoryName, ownerStateName, ownerStateTone } from './labels'
import { OwnerInvitations } from './OwnerInvitations'
import { brandQuery, type BrandDetail } from './queries'

/** Which form is open. The part with the actions of operators has forms of its own. */
type Part = 'general' | 'owner' | { enforcement: string }

/** Parts of the page that belong to other features, so the app passes them in. */
interface OtherParts<Part> {
  /** Whether the brand is approved, and the way to its reviews. */
  verification: Part
  /** What the brand may do. */
  activities: Part
  /** What operators did about the brand. */
  Enforcement: EnforcementPart
}

export function BrandPage({
  verification,
  activities,
  Enforcement,
}: OtherParts<(brandId: string) => ReactNode>) {
  const { id = '' } = useParams()
  return (
    <Brand
      key={id}
      id={id}
      verification={verification(id)}
      activities={activities(id)}
      Enforcement={Enforcement}
    />
  )
}

function Brand({
  id,
  verification,
  activities,
  Enforcement,
}: { id: string } & OtherParts<ReactNode>) {
  const brand = useQuery(brandQuery(id))
  const heading = useRef<HTMLHeadingElement>(null)
  const [notice, setNotice] = useState('')
  const { data } = brand

  // What was asked about may be gone from the screen afterwards, so focus goes to the top of the page.
  const focusTop = () => heading.current?.focus()
  const done = (message: string) => {
    setNotice(message)
    focusTop()
  }

  return (
    <div className="space-y-4">
      <title>{`${data?.name ?? 'แบรนด์'} | Coffee Collective`}</title>
      <PageHeader
        title={data?.name ?? 'แบรนด์'}
        headingRef={heading}
        notice={notice}
        actions={
          <Link
            to={`/audit-records?type=brand&target=${id}`}
            className={buttonVariants({ variant: 'quiet' })}
          >
            <ScrollText />
            ดูบันทึกการแก้ไข
          </Link>
        }
        back={
          <Link to="/brands" className="underline underline-offset-4">
            แบรนด์ทั้งหมด
          </Link>
        }
      />
      {brand.isError && (
        <div className="space-y-3">
          <ErrorAlert
            error={brand.error}
            hint={data && 'ข้อมูลด้านล่างเป็นข้อมูลก่อนหน้า และอาจไม่ตรงกับตอนนี้'}
          />
          <Button variant="quiet" loading={brand.isFetching} onClick={() => void brand.refetch()}>
            ลองอีกครั้ง
          </Button>
        </div>
      )}
      {brand.isPending && <Spinner>กำลังโหลดแบรนด์</Spinner>}
      {data && (
        <Parts
          brand={data}
          verification={verification}
          activities={activities}
          Enforcement={Enforcement}
          onDone={done}
          onStart={() => setNotice('')}
          focusTop={focusTop}
        />
      )}
    </div>
  )
}

/** Every part is for reading until it is opened, and one form is open at a time. */
function Parts({
  brand,
  verification,
  activities,
  Enforcement,
  onDone,
  onStart,
  focusTop,
}: {
  brand: BrandDetail
  onDone: (message: string) => void
  onStart: () => void
  focusTop: () => void
} & OtherParts<ReactNode>) {
  const generalHeading = useRef<HTMLHeadingElement>(null)
  const ownerHeading = useRef<HTMLHeadingElement>(null)
  const enforcementHeading = useRef<HTMLHeadingElement>(null)
  const focusPart = (part: Part) =>
    (part === 'general'
      ? generalHeading
      : part === 'owner'
        ? ownerHeading
        : enforcementHeading
    ).current?.focus()
  const form = useOpenForm(focusPart)
  const { editing, isUnsaved, setIsUnsaved: onUnsaved } = form
  const enforcement = typeof editing === 'object' ? editing.enforcement : undefined
  const open = (next?: Part) => {
    if (next) onStart()
    form.open(next)
  }
  const saved = (message: string) => {
    form.close()
    onDone(message)
  }

  const parts = [
    {
      id: 'general',
      name: 'ข้อมูลทั่วไป',
      summary: brand.categories.map(categoryName).join(' · '),
      isUnsaved: isUnsaved && editing === 'general',
    },
    {
      id: 'owner',
      name: 'เจ้าของและคำเชิญ',
      summary: ownerStateName(brand.ownerState),
      isUnsaved: isUnsaved && editing === 'owner',
    },
    { id: 'verification', name: 'การยืนยันแบรนด์', summary: 'ผลอนุมัติและช่องทาง' },
    { id: 'activities', name: 'กิจกรรมของแบรนด์', summary: 'สิ่งที่แบรนด์ทำได้ตอนนี้' },
    {
      id: 'enforcement',
      name: 'มาตรการ',
      summary: 'คำเตือนและการซ่อน',
      isUnsaved: isUnsaved && !!enforcement,
    },
  ]
  const hasOwner = brand.ownerState === 'active'

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav parts={parts} />

      <div className="min-w-0 space-y-4">
        <div id="general" className="scroll-mt-5">
          <Panel
            flush
            title="ข้อมูลทั่วไป"
            headingRef={generalHeading}
            aside={
              editing !== 'general' && (
                <Button
                  variant="quiet"
                  size="small"
                  aria-label="แก้ไข – ข้อมูลทั่วไป"
                  onClick={() => open('general')}
                >
                  <Pencil />
                  แก้ไข
                </Button>
              )
            }
          >
            {editing === 'general' ? (
              <EditBrand
                brand={brand}
                onUnsaved={onUnsaved}
                onSaved={saved}
                onCancel={() => open()}
              />
            ) : (
              <BrandFacts brand={brand} />
            )}
          </Panel>
        </div>

        <div id="owner" className="scroll-mt-5">
          <Panel
            flush
            title="เจ้าของและคำเชิญ"
            headingRef={ownerHeading}
            aside={
              editing !== 'owner' && (
                <Button variant="quiet" size="small" onClick={() => open('owner')}>
                  <UserPlus />
                  {hasOwner ? 'เปลี่ยนเจ้าของ' : 'เชิญเจ้าของ'}
                </Button>
              )
            }
          >
            <Facts
              items={[
                [
                  'เจ้าของปัจจุบัน',
                  <span key="owner" className="flex flex-wrap items-center gap-x-3 gap-y-1">
                    {brand.ownerEmail}
                    <Status tone={ownerStateTone(brand.ownerState)}>
                      {ownerStateName(brand.ownerState)}
                    </Status>
                  </span>,
                ],
              ]}
            />
            {editing === 'owner' && (
              <InviteOwnerForm
                brand={brand}
                onUnsaved={onUnsaved}
                onInvited={saved}
                onCancel={() => open()}
                focusTop={focusTop}
              />
            )}
            <OwnerInvitations brand={brand} onDone={onDone} focusTop={focusTop} />
          </Panel>
        </div>

        <div id="verification" className="scroll-mt-5">
          <Panel flush title="การยืนยันแบรนด์">
            {verification}
          </Panel>
        </div>

        <div id="activities" className="scroll-mt-5">
          <Panel flush title="กิจกรรมของแบรนด์">
            {activities}
          </Panel>
        </div>

        <div id="enforcement" className="scroll-mt-5">
          <Enforcement
            headingRef={enforcementHeading}
            editing={enforcement}
            onOpen={(next) => open({ enforcement: next })}
            formProps={{
              brandId: brand.id,
              onUnsaved,
              onSaved: saved,
              onCancel: () => open(),
              focusTop,
            }}
          />
        </div>
      </div>

      <ConfirmDialog {...form.discard}>
        <p>
          สิ่งที่กรอกใน
          {enforcement ? 'มาตรการ' : editing === 'owner' ? 'เจ้าของและคำเชิญ' : 'ข้อมูลทั่วไป'}
          จะหายไป
        </p>
      </ConfirmDialog>
    </div>
  )
}
