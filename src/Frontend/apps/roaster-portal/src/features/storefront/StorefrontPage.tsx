import { LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Alert, Button, ConfirmDialog, PageHeader } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { headerPart } from '@origin/storefront-view'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { LayoutTemplate, Monitor, Pencil, Smartphone, Store, Undo2 } from 'lucide-react'
import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useLostAccess } from '../../shared/access'
import { api } from '../../shared/api'
import { HiddenNotice } from '../../shared/HiddenNotice'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { SaveBar } from '../../shared/SaveBar'
import {
  countLeftOut,
  countUnfinished,
  findProblems,
  fingerprint,
  isBlank,
  isKnown,
  isTemplate,
  missingIn,
  sectionOf,
  sectionOrder,
  startValues,
  toContent,
  toField,
  toValues,
  toView,
  withoutImage,
  withTemplate,
  type PartType,
  type Problems,
  type SectionId,
  type StorefrontValues,
  type TemplateCode,
} from './content-values'
import type { EditablePart, FramePage } from './frame-messages'
import {
  fieldErrors,
  partActions,
  saveErrors,
  sectionNames,
  storefrontErrors,
  templateTexts,
} from './labels'
import {
  addressQuery,
  channelsQuery,
  draftQuery,
  isSeen,
  libraryQuery,
  productsQuery,
  storefrontKey,
  type Content,
  type StorefrontDraft,
} from './queries'
import { SectionList } from './SectionList'
import { ShopBar } from './ShopBar'
import { StorefrontFrame } from './StorefrontFrame'
import { TemplateChoice } from './TemplateChoice'
import { useIsWide } from './use-is-wide'

/** The server can first wait for another save of the same brand. */
const saveTimeoutMs = 30_000
const watchEveryMs = 2_000
const watchForMs = 60_000

export function StorefrontPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [isWatching, setIsWatching] = useState(true)
  const storefront = useQuery({
    ...draftQuery,
    // The worker decides about a request to publish without anything being done here.
    refetchInterval: ({ state }) =>
      isWatching && state.data?.publicationStatus === 'pending' ? watchEveryMs : false,
  })
  const isWaiting = storefront.data?.publicationStatus === 'pending'
  useEffect(() => {
    if (!isWaiting || !isWatching) return
    const timer = setTimeout(() => setIsWatching(false), watchForMs)
    return () => clearTimeout(timer)
  }, [isWaiting, isWatching])
  const address = useQuery(addressQuery)
  // Any of them can be the first to learn that access has ended.
  const others = [address, useQuery(libraryQuery), useQuery(productsQuery), useQuery(channelsQuery)]
  const isLost = useLostAccess(
    [storefront, ...others].map(({ error }) => error).find(isRefused) ?? null,
    storefrontKey,
  )
  const draft = isLost ? undefined : storefront.data
  const isUnseen = !!draft && isSeen(draft, address.data) === false

  return (
    <div className="space-y-4">
      <title>หน้าร้าน | Coffee Collective</title>
      <PageHeader
        title="หน้าร้าน"
        headingRef={heading}
        description={
          isUnseen
            ? 'ลูกค้ายังไม่เห็นหน้านี้ แก้ได้เต็มที่'
            : 'ลูกค้าเห็นเฉพาะฉบับที่เผยแพร่แล้ว สิ่งที่แก้ยังไม่แสดงจนกว่าจะเผยแพร่'
        }
      />
      <InactiveNotice also="ระหว่างนี้หน้าร้านที่มีสินค้าอยู่จะเผยแพร่ไม่ได้" />
      <LoadState
        query={{ ...storefront, data: draft }}
        loading="กำลังโหลดหน้าร้าน"
        texts={storefrontErrors}
      />
      {draft?.isRestricted && <HiddenNotice name="หน้าร้าน" />}
      {draft &&
        (isKnown(draft.content) ? (
          <Editor
            draft={draft}
            isUnseen={isUnseen}
            watch={{ isOn: isWatching, start: () => setIsWatching(true) }}
            focusTop={() => heading.current?.focus()}
          />
        ) : (
          <div className="space-y-3">
            <Alert>หน้านี้เป็นรุ่นเก่ากว่าหน้าร้านที่บันทึกไว้ โหลดหน้านี้ใหม่ก่อน จึงจะแก้ไขได้</Alert>
            <Button variant="quiet" onClick={() => window.location.reload()}>
              โหลดหน้านี้ใหม่
            </Button>
          </div>
        ))}
    </div>
  )
}

const isRefused = (error: Error | null) =>
  error instanceof ProblemDetailsError && [403, 404].includes(error.status)

/** What the person is working on, from the draft that they started with. */
interface Work {
  base: StorefrontDraft
  now: StorefrontValues
  /** The states before each change that is not saved, and the part that the change was in. */
  past: { values: StorefrontValues; openId?: SectionId }[]
  /** The text that was changed last. More typing in it is the same step. */
  lastField?: string
}

const startWork = (draft: StorefrontDraft): Work | undefined => {
  const now = toValues(draft.content)
  return now && { base: draft, now, past: [] }
}

/**
 * The API replaces the whole draft, so all parts have one version. `draft` follows the server. The work keeps the
 * version it started from until the person loads a newer one.
 */
function Editor({
  draft,
  isUnseen,
  watch,
  focusTop,
}: {
  draft: StorefrontDraft
  /** Whether it is certain that guests see no version of the page. */
  isUnseen: boolean
  watch: { isOn: boolean; start: () => void }
  focusTop: () => void
}) {
  const client = useQueryClient()
  const [work, setWork] = useState(() => startWork(draft))
  // Someone else chose the template while this page still asked for it.
  if (!work && isTemplate(draft.content.theme.template)) setWork(startWork(draft))
  const [isChoosing, setIsChoosing] = useState(false)
  const [openId, setOpenId] = useState<SectionId | undefined>('hero')
  const [tab, setTab] = useState<'fields' | 'page'>('fields')
  const [device, setDevice] = useState<'desktop' | 'phone'>('desktop')
  const isWide = useIsWide()
  const [announcement, setAnnouncement] = useState('')
  /** Fields that the server refused, until something changes there. */
  const [refused, setRefused] = useState<Problems>({})
  /** The last save without a good answer. It may have been stored, so sending the same page again keeps its ID. */
  const [attempt, setAttempt] = useState<{ saveId: string; fingerprint?: string }>()

  const products = useQuery(productsQuery)
  const channels = useQuery(channelsQuery)

  const base = work && toValues(work.base.content)
  const isDirty = !!work && fingerprint(work.now) !== fingerprint(base)
  const problems = useMemo(
    () => (work ? { ...refused, ...findProblems(work.now) } : {}),
    [work, refused],
  )
  const guard = useOpenForm(focusTop)
  const { setIsUnsaved } = guard
  useEffect(() => setIsUnsaved(isDirty), [setIsUnsaved, isDirty])

  // The element can still be closed, disabled or on the other tab when a change asks for focus.
  const root = useRef<HTMLDivElement>(null)
  const focusNext = useRef<(() => void) | undefined>(undefined)
  const [, setFocusRequests] = useState(0)
  const focusLater = (selector: string) => {
    focusNext.current = () => {
      const element = root.current?.querySelector<HTMLElement>(selector)
      element?.focus({ preventScroll: true })
      element?.scrollIntoView({ block: 'nearest' })
    }
    // Nothing else has to change on the page.
    setFocusRequests((count) => count + 1)
  }

  const change = (
    update: (values: StorefrontValues) => StorefrontValues,
    field?: string,
    section = openId,
  ) => {
    setAnnouncement('')
    setRefused((before) =>
      Object.fromEntries(Object.entries(before).filter(([name]) => sectionOf(name) !== section)),
    )
    setWork((current) => {
      if (!current) return current
      const next = update(current.now)
      const isSameStep = !!field && field === current.lastField
      return {
        ...current,
        now: next,
        past: isSameStep
          ? current.past
          : [...current.past, { values: current.now, openId: section }],
        lastField: field,
      }
    })
  }
  const undo = () => {
    const last = work?.past.at(-1)
    if (!work || !last) return
    setWork({ ...work, now: last.values, past: work.past.slice(0, -1), lastField: undefined })
    setRefused({})
    if (last.openId) setOpenId(last.openId)
    setAnnouncement('เลิกทำแล้ว')
    // The button cannot be pressed any more.
    if (work.past.length === 1) focusLater('[type="submit"]')
  }
  const forgetPicture = (imageId: string) =>
    setWork(
      (current) =>
        current && {
          ...current,
          past: current.past.map((step) => ({
            ...step,
            values: withoutImage(step.values, imageId),
          })),
        },
    )

  const adopt = (next: StorefrontDraft) => {
    setWork(startWork(next))
    setAttempt(undefined)
    setRefused({})
  }

  const save = useMutation({
    mutationFn: ({ content, saveId, version }: SaveRequest) =>
      api.put('/api/v1/brand/storefront/draft', {
        body: { version, saveId, content },
        timeoutMs: saveTimeoutMs,
      }),
    onSuccess: async (next) => {
      await client.cancelQueries({ queryKey: draftQuery.queryKey })
      client.setQueryData(draftQuery.queryKey, next)
      adopt(next)
      setAnnouncement(savedNote(toValues(next.content)))
      // Which images are in use has changed.
      void client.invalidateQueries({ queryKey: libraryQuery.queryKey })
    },
    onError: (error, { content }) => {
      const fields = refusedFields(error, content)
      setRefused(fields)
      showProblem(fields)
      // Not awaited, because these reads try again for a while when the server has a problem.
      void client.invalidateQueries({ queryKey: storefrontKey })
    },
  })

  // A save without an answer can still have arrived. Then the newer draft on the server is this person's own.
  const hasArrived = !!attempt && fingerprint(toValues(draft.content)) === attempt.fingerprint
  const isStale = !!work && !save.isPending && draft.version !== work.base.version && !hasArrived

  // Fields are disabled while the page is saved, and a disabled field loses focus.
  useEffect(() => {
    if (save.isPending) return
    focusNext.current?.()
    focusNext.current = undefined
  })

  const showProblem = (found: Problems) => {
    const [first] = Object.keys(found)
    if (!first) return
    if (!Object.keys(found).some((field) => sectionOf(field) === openId))
      setOpenId(sectionOf(first))
    setTab('fields')
    focusLater('[aria-invalid="true"], [data-invalid] button:not(:disabled)')
  }

  const submit = () => {
    if (!work || save.isPending || isStale) return
    save.reset()
    const found = findProblems(work.now)
    if (Object.keys(found).length > 0) {
      showProblem(found)
      setAnnouncement('ยังบันทึกไม่ได้ มีจุดที่ต้องแก้ก่อน')
      return
    }
    if (!isDirty) {
      setAnnouncement(savedNote(work.now))
      return
    }
    const next = fingerprint(work.now)
    const saveId = attempt && attempt.fingerprint === next ? attempt.saveId : crypto.randomUUID()
    setAttempt({ saveId, fingerprint: next })
    const before = document.activeElement
    focusNext.current = () => {
      if (before instanceof HTMLElement && before.isConnected) before.focus()
    }
    save.mutate({
      content: toContent(work.now),
      saveId,
      version: hasArrived ? draft.version : work.base.version,
    })
  }
  const load = () =>
    guard.leave(() => {
      save.reset()
      adopt(draft)
      setAnnouncement('โหลดหน้าร้านล่าสุดแล้ว')
      focusTop()
    })

  const { publicName } = draft
  const page = useMemo((): FramePage | undefined => {
    if (!work || products.isPending || channels.isPending) return undefined
    const { now } = work
    const view = toView(now, {
      publicName,
      products: products.data ?? [],
      channels: channels.data ?? [],
    })
    const parts: Record<string, EditablePart> = {
      [headerPart]: { action: partActions.header, isOpen: openId === 'hero' },
    }
    for (const block of view.blocks) {
      const type = block.type as PartType
      const isEmpty = isBlank(block)
      const need = missingIn(type, now.parts[type])
      parts[block.id] = {
        action: partActions[type],
        isOpen: openId === type,
        isBlank: isEmpty,
        missing: need
          ? `${sectionNames[type]}: ${need} ส่วนนี้จึงจะแสดงให้ลูกค้าเห็น`
          : isEmpty
            ? `${sectionNames[type]}: รายการที่เลือกไว้ยังแสดงไม่ได้ตอนนี้`
            : undefined,
      }
    }
    return { view, parts }
  }, [
    work,
    publicName,
    products.isPending,
    products.data,
    channels.isPending,
    channels.data,
    openId,
  ])

  const openFromPage = (partId: string) => {
    if (!work) return
    const { template, parts } = work.now
    const id = sectionOrder(template).find(
      (other) => other !== 'colors' && parts[other].id === partId,
    )
    const next = id ?? 'hero'
    setOpenId(next)
    setTab('fields')
    focusLater(`[data-section="${next}"] button`)
  }

  const start = useMemo(
    () => startValues(draft, products.data ?? [], channels.data ?? []),
    [draft, products.data, channels.data],
  )
  const choose = (template: TemplateCode) => {
    if (!work) {
      const now = withTemplate(start, template)
      setWork({ base: draft, now, past: [] })
    } else if (template !== work.now.template) change((values) => withTemplate(values, template))
    setIsChoosing(false)
    focusTop()
  }
  const choiceHeading = useRef<HTMLHeadingElement>(null)
  useEffect(() => {
    if (isChoosing) choiceHeading.current?.focus()
  }, [isChoosing])

  if (!work && !(products.data && channels.data))
    return (
      <>
        <LoadState query={products} loading="กำลังโหลดสินค้า" texts={storefrontErrors} />
        {!products.isPending && (
          <LoadState query={channels} loading="กำลังโหลดช่องทาง" texts={storefrontErrors} />
        )}
      </>
    )

  const discard = (
    <ConfirmDialog {...guard.discard} onClosed={focusTop}>
      <p>สิ่งที่แก้ไขในหน้าร้านและยังไม่ได้บันทึกจะหายไป</p>
    </ConfirmDialog>
  )
  if (!work || isChoosing)
    return (
      <>
        <TemplateChoice
          headingRef={choiceHeading}
          codes={draft.templates.filter(isTemplate)}
          values={work?.now ?? start}
          current={work?.now.template}
          leftOut={work ? 0 : countLeftOut(draft.content)}
          publicName={publicName}
          products={products.data ?? []}
          channels={channels.data ?? []}
          onChoose={choose}
        />
        {discard}
      </>
    )

  return (
    <div ref={root}>
      <p role="status" className="sr-only">
        {announcement}
      </p>
      <ShopBar
        draft={draft}
        canPublish={!isDirty && !isStale && !save.isPending}
        isDirty={isDirty}
        watch={watch}
      />
      <Choices
        label="มุมมอง"
        className="mb-3 flex lg:hidden"
        value={tab}
        onChange={setTab}
        options={[
          { value: 'fields', name: 'แก้ไข', icon: <Pencil /> },
          { value: 'page', name: 'ดูหน้าร้าน', icon: <Store /> },
        ]}
      />
      <form
        noValidate
        aria-label="แก้ไขหน้าร้าน"
        onSubmit={(event) => {
          event.preventDefault()
          submit()
        }}
      >
        <div className="grid items-start gap-5 lg:grid-cols-[22rem_minmax(0,1fr)] xl:grid-cols-[25rem_minmax(0,1fr)]">
          <fieldset
            disabled={save.isPending}
            className={`min-w-0 overflow-clip rounded-plate border bg-background ${tab === 'fields' ? '' : 'max-lg:hidden'}`}
          >
            <div className="flex items-center justify-between gap-3 py-2 pr-3 pl-4">
              <p>
                แบบ: <span className="font-semibold">{templateTexts[work.now.template].name}</span>
              </p>
              <Button variant="quiet" size="small" onClick={() => setIsChoosing(true)}>
                <LayoutTemplate />
                เปลี่ยนแบบ
              </Button>
            </div>
            <SectionList
              values={work.now}
              problems={problems}
              onChange={change}
              onPictureDeleted={forgetPicture}
              openId={openId}
              onOpen={setOpenId}
              publicName={publicName}
              palettes={draft.palettes}
              products={products.data}
              channels={channels.data}
            />
          </fieldset>
          <div className={`min-w-0 lg:sticky lg:top-5 ${tab === 'page' ? '' : 'max-lg:hidden'}`}>
            <div className="mb-2.5 flex min-h-10 items-center justify-between gap-3">
              <p className="text-muted-foreground">กดที่ส่วนไหนของหน้าก็แก้ส่วนนั้นได้</p>
              <Choices
                label="ขนาดหน้าจอ"
                className="flex shrink-0 max-lg:hidden"
                value={device}
                onChange={setDevice}
                options={[
                  { value: 'desktop', name: 'คอมพิวเตอร์', icon: <Monitor /> },
                  { value: 'phone', name: 'มือถือ', icon: <Smartphone /> },
                ]}
              />
            </div>
            <div className="h-[max(24rem,calc(100dvh-15rem))] overflow-clip rounded-plate border bg-ivory-cream-floor">
              <StorefrontFrame
                page={page}
                device={isWide ? device : 'phone'}
                onPress={openFromPage}
              />
            </div>
          </div>
        </div>
        <div className="sticky bottom-0 z-10 bg-background pt-3 pb-3">
          <SaveBar
            stale={isStale ? storefrontErrors.storefront_changed : undefined}
            onLoad={load}
            error={save.error}
            texts={saveErrors}
            note={
              save.isPending
                ? 'กำลังบันทึก'
                : isDirty
                  ? 'มีการแก้ไขที่ยังไม่ได้บันทึก'
                  : savedNote(work.now, isUnseen)
            }
          >
            {/* Together on the next line when the note leaves no room. */}
            <div className="ml-auto flex gap-2">
              <Button
                variant="quiet"
                disabled={work.past.length === 0 || save.isPending}
                onClick={undo}
              >
                <Undo2 />
                เลิกทำ
              </Button>
              <Button type="submit" loading={save.isPending} disabled={isStale}>
                บันทึก
              </Button>
            </div>
          </SaveBar>
        </div>
      </form>
      {discard}
    </div>
  )
}

interface SaveRequest {
  content: Content
  saveId: string
  version: number
}

/** An announcement stays on the page, so it leaves out whether guests see it, which can change. */
const savedNote = (values?: StorefrontValues, isUnseen = false) => {
  const count = values ? countUnfinished(values) : 0
  if (count > 0) return `บันทึกแล้ว ยังมี ${count} ส่วนที่รอใส่ข้อมูล`
  return isUnseen ? 'บันทึกแล้ว ลูกค้ายังไม่เห็นหน้านี้' : 'บันทึกแล้ว'
}

function refusedFields(error: Error, content: Content): Problems {
  if (!(error instanceof ProblemDetailsError)) return {}
  return Object.fromEntries(
    Object.entries(error.fieldErrors).flatMap(([name, [first]]) => {
      const field = toField(name, content)
      return field ? [[field, fieldErrors[first?.code ?? ''] ?? 'ตรวจสอบช่องนี้']] : []
    }),
  )
}

/** One of a few, where each has a picture and a name. */
function Choices<Value extends string>({
  label,
  className,
  value,
  onChange,
  options,
}: {
  label: string
  className: string
  value: Value
  onChange: (value: Value) => void
  options: { value: Value; name: string; icon: ReactNode }[]
}) {
  return (
    <div role="group" aria-label={label} className={`rounded-pill bg-ivory-cream p-1 ${className}`}>
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={option.value === value}
          className="flex min-h-8 flex-1 items-center justify-center gap-1.5 rounded-pill px-3.5 whitespace-nowrap hover:bg-foreground/5 aria-pressed:bg-primary aria-pressed:font-medium aria-pressed:text-primary-foreground pointer-coarse:min-h-11 [&_svg]:size-4"
          onClick={() => onChange(option.value)}
        >
          {option.icon}
          {option.name}
        </button>
      ))}
    </div>
  )
}
