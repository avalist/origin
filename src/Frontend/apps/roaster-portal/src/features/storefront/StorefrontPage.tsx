import { zodResolver } from '@hookform/resolvers/zod'
import { LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Panel, SectionNav } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Eye } from 'lucide-react'
import { useEffect, useImperativeHandle, useRef, useState, type Ref } from 'react'
import { useForm, useWatch, type FieldPath } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { useLostAccess } from '../../shared/access'
import { api } from '../../shared/api'
import { SaveBar } from '../../shared/SaveBar'
import { BlockList } from './BlockList'
import {
  fingerprint,
  maxBlocks,
  storefrontSchema,
  toContent,
  toValues,
  usesImage,
  type StorefrontValues,
} from './content-values'
import { fieldErrors, paletteName, saveErrors, storefrontErrors } from './labels'
import { Library } from './Library'
import {
  channelsQuery,
  draftQuery,
  libraryQuery,
  productsQuery,
  storefrontKey,
  type StorefrontDraft,
} from './queries'
import { ThemeFields } from './ThemeFields'

/** The server can wait 10 seconds for the CMS, and before that for another save of the same brand. */
const saveTimeoutMs = 30_000

export function StorefrontPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const editor = useRef<EditorHandle>(null)
  const storefront = useQuery(draftQuery)
  // Any of them can be the first to learn that access has ended.
  const others = [useQuery(libraryQuery), useQuery(productsQuery), useQuery(channelsQuery)]
  const isLost = useLostAccess(
    [storefront, ...others].map(({ error }) => error).find(isRefused) ?? null,
    storefrontKey,
  )
  const draft = isLost ? undefined : storefront.data

  return (
    <div className="space-y-4">
      <title>หน้าร้าน | Coffee Collective</title>
      <PageHeader
        title="หน้าร้าน"
        headingRef={heading}
        description="ฉบับร่าง ผู้บริโภคยังไม่เห็น"
        actions={
          draft && (
            <Button variant="quiet" onClick={() => editor.current?.preview()}>
              <Eye />
              ดูตัวอย่าง
            </Button>
          )
        }
        notice={notice}
      />
      <LoadState
        query={{ ...storefront, data: draft }}
        loading="กำลังโหลดหน้าร้าน"
        texts={storefrontErrors}
      />
      {draft && (
        <Editor
          ref={editor}
          draft={draft}
          onNotice={setNotice}
          focusTop={() => heading.current?.focus()}
        />
      )}
    </div>
  )
}

const isRefused = (error: Error | null) =>
  error instanceof ProblemDetailsError && [403, 404].includes(error.status)

interface EditorHandle {
  /** Opens the preview, which shows the saved draft, after saving what is unsaved. */
  preview: () => void
}

/**
 * The API replaces the whole draft, so the theme and the blocks are one form with one version. `draft` follows the
 * server. The form keeps the version it started from until the person loads a newer one.
 */
function Editor({
  ref,
  draft,
  onNotice,
  focusTop,
}: {
  ref: Ref<EditorHandle>
  draft: StorefrontDraft
  onNotice: (message: string) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const navigate = useNavigate()
  const [base, setBase] = useState(draft)
  /** The last save without a good answer. It may have been stored, so sending the same content again keeps its ID. */
  const [attempt, setAttempt] = useState<{ saveId: string; fingerprint: string }>()
  const [openId, setOpenId] = useState<string>()
  const form = useForm<StorefrontValues>({
    resolver: zodResolver(storefrontSchema),
    defaultValues: toValues(draft.content),
    // The first field that is wrong can be in a closed block. See `showProblems`.
    shouldFocusError: false,
  })
  const { isDirty } = form.formState
  const values = useWatch({ control: form.control }) as StorefrontValues
  const guard = useOpenForm(focusTop)
  const { isUnsaved, setIsUnsaved } = guard
  useEffect(() => {
    setIsUnsaved(isDirty)
    if (isDirty) onNotice('')
  }, [setIsUnsaved, isDirty, onNotice])

  // The guard lets go only after the form has rendered as saved.
  const [isPreviewing, setIsPreviewing] = useState(false)
  useEffect(() => {
    if (isPreviewing && !isUnsaved) void navigate('/storefront/preview')
  }, [isPreviewing, isUnsaved, navigate])

  const adopt = (next: StorefrontDraft) => {
    setBase(next)
    setAttempt(undefined)
    form.reset(toValues(next.content))
  }

  const save = useMutation({
    mutationFn: ({ content, saveId, version }: SaveRequest) =>
      api.put('/api/v1/brand/storefront', {
        body: { version, saveId, content },
        timeoutMs: saveTimeoutMs,
      }),
    onSuccess: async (next) => {
      await client.cancelQueries({ queryKey: draftQuery.queryKey })
      client.setQueryData(draftQuery.queryKey, next)
      adopt(next)
      onNotice('บันทึกฉบับร่างแล้ว')
      // Which images are in use has changed.
      void client.invalidateQueries({ queryKey: libraryQuery.queryKey })
    },
    onError: (error) => {
      if (showFieldErrors(error)) showProblems()
      // Not awaited, because these reads try again for a while when the server has a problem.
      void client.invalidateQueries({ queryKey: storefrontKey })
    },
  })

  // A save without an answer can still have arrived. Then the newer draft on the server is this person's own.
  const hasArrived = attempt !== undefined && fingerprint(draft.content) === attempt.fingerprint
  const isStale = !save.isPending && draft.version !== base.version && !hasArrived

  /** Fields are disabled while the draft is saved, and what is wrong can be in a block that still has to open. */
  const focusNext = useRef<() => void>(undefined)
  const [, setFocusRequests] = useState(0)
  const focusLater = (focus: () => void) => {
    focusNext.current = focus
    // Nothing else has to change on the page.
    setFocusRequests((count) => count + 1)
  }
  useEffect(() => {
    if (save.isPending) return
    focusNext.current?.()
    focusNext.current = undefined
  })
  const element = useRef<HTMLFormElement>(null)
  const showProblems = () => {
    const blocks = form.getValues('blocks')
    const isWrong = (path: FieldPath<StorefrontValues>) => form.getFieldState(path).invalid
    const isThemeWrong = (['palette', 'logoImageId', 'bannerImageId'] as const).some(isWrong)
    const wrong = blocks.filter((_, index) => isWrong(`blocks.${index}`))
    if (!isThemeWrong && wrong[0] && !wrong.some(({ id }) => id === openId)) setOpenId(wrong[0].id)
    focusLater(() =>
      element.current
        ?.querySelector<HTMLElement>(
          '[aria-invalid="true"], [data-invalid] :is(button, select):not(:disabled)',
        )
        ?.focus(),
    )
  }
  const showFieldErrors = (error: Error) => {
    if (!(error instanceof ProblemDetailsError)) return false
    const names = Object.keys(error.fieldErrors).filter(isField)
    for (const name of names) {
      const code = error.fieldErrors[name]?.[0]?.code ?? ''
      form.setError(toPath(name), { message: fieldErrors[code] ?? 'ตรวจสอบช่องนี้' })
    }
    return names.length > 0
  }

  /** Saves what is unsaved. If that fails, `then` does not run. */
  const afterSaving = async (then: () => void) => {
    if (save.isPending || isStale) return
    save.reset()
    if (!isDirty) {
      then()
      return
    }
    let isValid = false
    await form.handleSubmit((valid) => {
      isValid = true
      const content = toContent(valid)
      const next = fingerprint(content)
      const saveId = attempt?.fingerprint === next ? attempt.saveId : crypto.randomUUID()
      setAttempt({ saveId, fingerprint: next })
      // A disabled field loses focus.
      const before = document.activeElement
      focusNext.current = () => {
        if (before instanceof HTMLElement && before.isConnected) before.focus()
      }
      save.mutate(
        { content, saveId, version: hasArrived ? draft.version : base.version },
        { onSuccess: then },
      )
    })()
    if (!isValid) showProblems()
  }
  useImperativeHandle(ref, () => ({
    preview: () => void afterSaving(() => setIsPreviewing(true)),
  }))
  const load = () =>
    guard.leave(() => {
      save.reset()
      adopt(draft)
      onNotice('โหลดข้อมูลล่าสุดแล้ว')
      focusTop()
    })

  const blocksHeading = useRef<HTMLHeadingElement>(null)
  const images = useQuery(libraryQuery).data?.images

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav
        parts={[
          { id: 'theme', name: 'ธีม', summary: `ชุดสี${paletteName(values.palette)}` },
          { id: 'blocks', name: 'บล็อก', summary: `${values.blocks.length} จาก ${maxBlocks} บล็อก` },
          { id: 'library', name: 'คลังภาพ', summary: images ? `${images.length} ภาพ` : '' },
        ]}
      />
      <form
        ref={element}
        noValidate
        aria-label="แก้ไขหน้าร้าน"
        className="min-w-0 space-y-4"
        onSubmit={(event) => {
          event.preventDefault()
          if (isDirty) void afterSaving(() => {})
        }}
      >
        <fieldset disabled={save.isPending} className="min-w-0 space-y-4">
          <div id="theme" className="scroll-mt-5">
            <Panel title="ธีม">
              <ThemeFields form={form} palettes={draft.palettes} />
            </Panel>
          </div>
          <div id="blocks" className="scroll-mt-5">
            <Panel title="บล็อก" headingRef={blocksHeading}>
              <BlockList
                form={form}
                openId={openId}
                onOpen={setOpenId}
                focusSection={() => blocksHeading.current?.focus()}
              />
            </Panel>
          </div>
        </fieldset>
        <div id="library" className="scroll-mt-5">
          <Library
            isUsed={(imageId) => usesImage(values, imageId)}
            isLocked={save.isPending}
            onNotice={onNotice}
          />
        </div>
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
                : 'บันทึกครบแล้ว ยังไม่มีการแก้ไขใหม่'
          }
        >
          <Button type="submit" loading={save.isPending} disabled={isStale}>
            บันทึกฉบับร่าง
          </Button>
        </SaveBar>
      </form>
      <ConfirmDialog {...guard.discard} onClosed={focusTop}>
        <p>สิ่งที่แก้ไขในหน้าร้านและยังไม่ได้บันทึกจะหายไป</p>
      </ConfirmDialog>
    </div>
  )
}

interface SaveRequest {
  content: ReturnType<typeof toContent>
  saveId: string
  version: number
}

const isField = (name: string) =>
  /^(theme\.(palette|logoImageId|bannerImageId)|blocks\[\d+\]\.(heading|text|imageId|imageAlt|images(\[\d+\]\.(imageId|alt))?|(productIds|channelIds)(\[\d+\])?))$/.test(
    name,
  )
/** The server writes `theme.palette` and `blocks[0].heading`, and the form `palette` and `blocks.0.heading`. */
const toPath = (name: string) =>
  name.replace('theme.', '').replace(/\[(\d+)\]/g, '.$1') as FieldPath<StorefrontValues>
