import { zodResolver } from '@hookform/resolvers/zod'
import { LoadState } from '@origin/account'
import { ProblemDetailsError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Panel, SectionNav, Status } from '@origin/ui'
import { useOpenForm } from '@origin/ui/use-open-form'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode, type Ref, type RefObject } from 'react'
import { useForm, type FieldPath } from 'react-hook-form'
import { Link, useParams } from 'react-router'
import { api } from '../../shared/api'
import { useAccess } from '../../shared/access'
import { HiddenNotice } from '../../shared/HiddenNotice'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { categoryName } from '../../shared/labels'
import { SaveBar } from '../../shared/SaveBar'
import { DetailsFields } from './DetailsFields'
import { draftSchema, toReplacement, toValues, type DraftValues } from './draft-values'
import { ImageFields } from './ImageFields'
import {
  attributesOf,
  availabilityState,
  fieldErrors,
  listingState,
  missingItem,
  productErrors,
  reviewCause,
  sectionNames,
  type Section,
} from './labels'
import { OffersPanel, type Offers } from './OffersPanel'
import {
  draftQuery,
  optionsQuery,
  revisionQuery,
  revisionsQuery,
  useLostProducts,
  type CampaignUse,
  type Draft,
  type Term,
} from './queries'
import { RevisionHistory } from './RevisionHistory'
import { StatusPanel, UnpublishPanel } from './StatusPanel'
import { TasteFields } from './TasteFields'
import { Terms } from './terms'
import { VariantFields } from './VariantFields'

export function ProductPage() {
  const { id = '' } = useParams()
  return <Product key={id} id={id} />
}

function Product({ id }: { id: string }) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const statusHeading = useRef<HTMLHeadingElement>(null)
  const focusTop = () => heading.current?.focus()
  useEffect(() => heading.current?.focus(), [])
  const [notice, setNotice] = useState('')
  const product = useQuery(draftQuery(id))
  const options = useQuery(optionsQuery)
  const isLost = useLostProducts(product.error ?? options.error)
  const draft = isLost ? undefined : product.data
  const isReady = !!draft && !!options.data
  const failing = product.error || !options.error ? product : options
  const title = draft?.title ?? 'แบบร่างสินค้า'

  /** Someone else may have changed the draft or a term, or a change was applied although no answer arrived. */
  const refresh = () =>
    Promise.all(
      [draftQuery(id), optionsQuery, revisionsQuery(id)].map(({ queryKey }) =>
        client.invalidateQueries({ queryKey }),
      ),
    )
  // Here and not in the editor, because a product can be taken down after it can no longer be read.
  const [asked, setAsked] = useState<{ status?: string }>()
  const unpublish = useMutation({
    mutationFn: () => api.post('/api/v1/brand/products/{id}/unpublish', { path: { id } }),
    onMutate: () => setNotice(''),
    onSuccess: () => setNotice('เลิกเผยแพร่สินค้านี้แล้ว'),
    // Also after a failure, because someone else may have been first or no answer arrived.
    onSettled: refresh,
  })
  const lostCode =
    isLost && failing.error instanceof ProblemDetailsError ? failing.error.code : undefined
  const isOutOfScope = lostCode === 'activity_unavailable' || lostCode === 'product_scope_denied'

  return (
    <div className="space-y-4">
      <title>{`${title} | Coffee Collective`}</title>
      <PageHeader
        title={title}
        headingRef={heading}
        back={
          <Link to="/products" className="underline underline-offset-4">
            สินค้า
          </Link>
        }
        description={draft && `${categoryName(draft.category)} · แบบร่างที่เห็นเฉพาะแบรนด์ของคุณ`}
        notice={notice}
      />
      <InactiveNotice />
      <LoadState
        query={{
          ...failing,
          data: isReady || undefined,
          isPending: !failing.error && !isReady,
        }}
        loading="กำลังโหลดแบบร่าง"
        texts={productErrors}
      />
      {draft?.isRestricted && <HiddenNotice name="สินค้า" />}
      {draft && options.data && (
        <Editor
          draft={draft}
          activeTerms={options.data.terms}
          onNotice={setNotice}
          refresh={refresh}
          statusHeading={statusHeading}
          unpublish={unpublish}
          askUnpublish={(status) => setAsked({ status })}
          focusTop={focusTop}
        />
      )}
      {isOutOfScope && !unpublish.isSuccess && (
        <UnpublishPanel
          headingRef={statusHeading}
          error={unpublish.error}
          onUnpublish={() => {
            unpublish.reset()
            setAsked({})
          }}
        />
      )}
      <ConfirmDialog
        open={!!asked}
        title="เลิกเผยแพร่สินค้านี้ใช่ไหม"
        action="ยืนยันเลิกเผยแพร่"
        cancel="กลับ"
        loading={unpublish.isPending}
        onCancel={() => setAsked(undefined)}
        onConfirm={() => unpublish.mutate(undefined, { onSettled: () => setAsked(undefined) })}
        // The part that asked may have left the page.
        onClosed={() => (statusHeading.current ?? heading.current)?.focus()}
      >
        <p>
          {asked?.status === 'review' || asked?.status === 'refused'
            ? 'ฉบับนี้จะไม่ถูกตรวจสอบต่อ แบบร่างและประวัติยังอยู่ หากเผยแพร่อีกครั้ง ฉบับใหม่ต้องผ่านการตรวจสอบก่อน'
            : 'สินค้านี้จะถูกซ่อนทันที และไม่มีฉบับก่อนหน้ามาแสดงแทน แบบร่างและประวัติยังอยู่'}
        </p>
      </ConfirmDialog>
    </div>
  )
}

const sections: Section[] = ['details', 'variants', 'taste', 'images']

/**
 * The API replaces the whole draft, so all sections are one form with one version. `draft` follows the server. The form
 * keeps the version it started from until the person loads a newer one.
 */
function Editor({
  draft,
  activeTerms,
  onNotice,
  refresh,
  statusHeading,
  unpublish,
  askUnpublish,
  focusTop,
}: {
  draft: Draft
  activeTerms: Term[]
  onNotice: (message: string) => void
  refresh: () => Promise<unknown>
  statusHeading: RefObject<HTMLHeadingElement | null>
  unpublish: { error: Error | null; reset: () => void }
  askUnpublish: (status?: string) => void
  focusTop: () => void
}) {
  const client = useQueryClient()
  const { id, category } = draft
  const { queryKey } = draftQuery(id)
  const [base, setBase] = useState(draft)
  // The same version can still learn that one of its terms was retired.
  const saved = draft.version === base.version ? draft : base
  const terms = new Terms(activeTerms, [...base.retiredTerms, ...draft.retiredTerms], category)
  const form = useForm<DraftValues>({
    resolver: zodResolver(draftSchema(terms.needsGrind)),
    defaultValues: toValues(draft),
    // Added variants would come last. The first one on the page is focused below instead.
    shouldFocusError: false,
  })
  const { isDirty, submitCount } = form.formState
  const [isOffersDirty, setIsOffersDirty] = useState(false)
  const isInactive = !!useAccess().data?.brand?.isInactive
  const element = useRef<HTMLFormElement>(null)
  const focusInvalid = () =>
    element.current
      ?.querySelector<HTMLElement>('[aria-invalid="true"], [data-invalid] button')
      ?.focus()
  useEffect(focusInvalid, [submitCount])
  const guard = useOpenForm(focusTop)
  const { setIsUnsaved } = guard
  useEffect(() => {
    setIsUnsaved(isDirty || isOffersDirty)
    if (isDirty || isOffersDirty) onNotice('')
  }, [setIsUnsaved, isDirty, isOffersDirty, onNotice])
  const headings = useRef<Partial<Record<Section, HTMLHeadingElement | null>>>({})
  const focusSection = (section: Section) => headings.current[section]?.focus()
  const missing = useRef<HTMLHeadingElement>(null)
  const offersHeading = useRef<HTMLHeadingElement>(null)

  const adopt = (next: Draft) => {
    setBase(next)
    form.reset(toValues(next))
  }
  /** Only while nothing in the form is unsaved. */
  const adoptLatest = () => {
    const latest = client.getQueryData(queryKey)
    if (latest) adopt(latest)
  }
  /**
   * For a change outside the form that gives the draft a new version, such as an image or a live price. Everything was
   * saved before it, so the form starts again from the new version.
   */
  const changedDraft = async (message: string) => {
    await client.invalidateQueries({ queryKey })
    adoptLatest()
    onNotice(message)
  }

  // A product that was never published has no history to ask for.
  const history = useQuery({ ...revisionsQuery(id), enabled: draft.review !== null })
  const isHistoryLost = useLostProducts(history.error)
  const revisions = isHistoryLost ? undefined : history.data

  const save = useMutation({
    mutationFn: (values: DraftValues) =>
      api.put('/api/v1/brand/products/{id}', {
        path: { id },
        body: toReplacement(values, base.version, terms.needsGrind),
      }),
    onSuccess: async (next) => {
      await client.cancelQueries({ queryKey })
      client.setQueryData(queryKey, next)
      adopt(next)
      onNotice('บันทึกแบบร่างแล้ว')
    },
    onError: async (error) => {
      if (showFieldErrors(error)) focusNext.current = focusInvalid
      await refresh()
    },
  })
  const attach = useMutation({
    mutationFn: ({ file, version }: { file: File; version: number }) =>
      api.uploadForm('/api/v1/brand/products/{id}/images', {
        path: { id },
        form: { file, rightsConfirmed: true, version },
      }),
    onSuccess: () => changedDraft('เพิ่มภาพแล้ว'),
    onError: refresh,
    onSettled: () => {
      focusNext.current = () => focusSection('images')
    },
  })
  const detach = useMutation({
    mutationFn: ({ imageId, version }: { imageId: string; version: number }) =>
      api.delete('/api/v1/brand/products/{id}/images/{imageId}', {
        path: { id, imageId },
        query: { version },
      }),
    onSuccess: () => changedDraft('นำภาพออกแล้ว'),
    onError: refresh,
  })

  const publish = useMutation({
    mutationFn: (version: number) =>
      api.post('/api/v1/brand/products/{id}/publish', { path: { id }, body: { version } }),
    onMutate: () => onNotice(''),
    onSuccess: ({ number, status, reviewCause: cause }) =>
      onNotice(
        status === 'review'
          ? `ฉบับที่ ${number} ต้องผ่านการตรวจสอบก่อน${cause ? ` เพราะ${reviewCause(cause)}` : ''}`
          : `เผยแพร่ฉบับที่ ${number} แล้ว`,
      ),
    onSettled: () => {
      focusNext.current = () => statusHeading.current?.focus()
      return refresh()
    },
  })

  /** What to warn about before publishing. `isKnown` is false if the server could not say whether a campaign stops. */
  const [warning, setWarning] = useState<{ version: number; isKnown: boolean }>()
  // Not a query, because every press must ask again.
  const askCampaign = useMutation<CampaignUse, Error, number>({
    mutationFn: () =>
      api.get('/api/v1/brand/products/{productId}/campaign-use', { path: { productId: id } }),
    onMutate: () => onNotice(''),
    onSuccess: ({ stopsCampaign }, version) => {
      if (stopsCampaign) setWarning({ version, isKnown: true })
      else publish.mutate(version)
    },
    onError: (_, version) => setWarning({ version, isKnown: false }),
  })

  const changeOffers = useMutation({
    mutationFn: ({ revisionId, offers }: { revisionId: string; offers: Offers }) =>
      api.put('/api/v1/brand/products/{id}/revisions/{revisionId}/offers', {
        path: { id, revisionId },
        body: offers,
      }),
    onMutate: () => onNotice(''),
    onSuccess: async ({ offersVersion, variants }, { revisionId }) => {
      const { queryKey } = revisionQuery(id, revisionId)
      await client.cancelQueries({ queryKey })
      const live = new Map(variants.map((variant) => [variant.id, variant]))
      client.setQueryData(
        queryKey,
        (content) =>
          content && {
            ...content,
            offersVersion,
            variants: content.variants.map((variant) => ({
              ...variant,
              livePriceThb: live.get(variant.id)?.priceThb ?? variant.livePriceThb,
              liveAvailability: live.get(variant.id)?.availability ?? variant.liveAvailability,
            })),
          },
      )
      await changedDraft('เปลี่ยนราคาและสถานะขายแล้ว')
    },
    onError: async (_, { revisionId }) => {
      await Promise.all([
        refresh(),
        client.invalidateQueries({ queryKey: revisionQuery(id, revisionId).queryKey }),
      ])
      adoptLatest()
    },
    onSettled: () => {
      // The version may no longer be published, and then its live values have left the page.
      focusNext.current = () => (offersHeading.current ?? statusHeading.current)?.focus()
    },
  })

  const isBusy =
    save.isPending ||
    attach.isPending ||
    detach.isPending ||
    askCampaign.isPending ||
    publish.isPending ||
    changeOffers.isPending
  const isStale = !isBusy && draft.version !== base.version
  /** Fields are disabled while something is saved, and a disabled field cannot take focus. */
  const focusNext = useRef<() => void>(undefined)
  useEffect(() => {
    if (isBusy) return
    focusNext.current?.()
    focusNext.current = undefined
  }, [isBusy])

  const showFieldErrors = (error: Error) => {
    if (!(error instanceof ProblemDetailsError)) return false
    const names = Object.keys(error.fieldErrors).filter(isField)
    for (const name of names) {
      const code = error.fieldErrors[name]?.[0]?.code ?? ''
      form.setError(toPath(name), { message: fieldErrors[code] ?? 'ตรวจสอบช่องนี้' })
    }
    return names.length > 0
  }
  const resetErrors = () => {
    save.reset()
    attach.reset()
    detach.reset()
    publish.reset()
    changeOffers.reset()
    unpublish.reset()
  }
  /** Gives the draft to work on, after saving what is unsaved. If that fails, `then` does not run. */
  const afterSaving = (then: (latest: Draft) => void) => {
    resetErrors()
    if (isStale) return
    if (!isDirty) then(draft)
    else void form.handleSubmit((values) => save.mutate(values, { onSuccess: then }))()
  }
  const load = () => {
    const replace = () => {
      resetErrors()
      adopt(draft)
      onNotice('โหลดข้อมูลล่าสุดแล้ว')
      focusTop()
    }
    // This only replaces the draft, so live values that are not saved are no reason to ask.
    if (isDirty) guard.leave(replace)
    else replace()
  }

  /** Only a complete draft can be published, and what was just saved may still lack something. */
  const saveAndPublish = () =>
    afterSaving(({ version, canPublish, review }) => {
      // A product that was never published cannot be in a campaign.
      if (canPublish) (review ? askCampaign : publish).mutate(version)
      else {
        onNotice('บันทึกแบบร่างแล้ว แต่ยังเผยแพร่ไม่ได้เพราะข้อมูลยังไม่ครบ')
        missing.current?.focus()
      }
    })

  const show = (code: string) => {
    // A disabled field cannot take focus.
    if (isBusy) {
      focusSection(missingItem(code).section)
      return
    }
    const attribute = attributesOf(category).find(({ field }) => field === code)
    const retiredVariant = form
      .getValues('variants')
      .findIndex((variant) => terms.isRetired(variant[code === 'grind' ? 'grind' : 'format']))
    if (attribute) form.setFocus(`attributes.${attribute.key}`)
    else if (code === 'cacao_percentage') form.setFocus('attributes.cacaoPercentage')
    else if (code === 'description') form.setFocus('description')
    else if (code === 'tastes' || code === 'taste') form.setFocus('tastes')
    else if (code === 'tag') form.setFocus('tags')
    else if ((code === 'format' || code === 'grind') && retiredVariant >= 0)
      form.setFocus(`variants.${retiredVariant}.${code}`)
    else focusSection(missingItem(code).section)
  }

  const summary = (section: Section) => {
    const count = saved.missing.filter((code) => missingItem(code).section === section).length
    return count > 0 ? `ยังขาด ${count} รายการ` : 'ครบแล้ว'
  }

  const body: Record<Section, ReactNode> = {
    details: <DetailsFields form={form} saved={saved} terms={terms} />,
    variants: (
      <VariantFields
        form={form}
        saved={saved}
        terms={terms}
        focusSection={() => focusSection('variants')}
      />
    ),
    taste: <TasteFields form={form} saved={saved} terms={terms} />,
    images: (
      <ImageFields
        form={form}
        productId={id}
        uploading={attach.isPending ? attach.variables.file : undefined}
        error={attach.error ?? detach.error}
        onUpload={(file, onDone) =>
          afterSaving(({ version }) => attach.mutate({ file, version }, { onSuccess: onDone }))
        }
        onRemove={(imageId) => afterSaving(({ version }) => detach.mutate({ imageId, version }))}
        focusSection={() => focusSection('images')}
      />
    ),
  }

  const published = draft.review?.status === 'published' ? draft.review : undefined

  return (
    <div className="grid items-start gap-4 xl:grid-cols-[13rem_minmax(0,60rem)]">
      <SectionNav
        parts={[
          { id: 'status', name: 'การเผยแพร่', summary: listingState(draft.review?.status).name },
          ...(published
            ? [
                {
                  id: 'offers',
                  name: 'ราคาที่แสดงอยู่',
                  summary: 'เปลี่ยนได้ทันที',
                  isUnsaved: isOffersDirty,
                },
              ]
            : []),
          ...sections.map((section) => ({
            id: section,
            name: sectionNames[section],
            summary: summary(section),
          })),
          ...(draft.review
            ? [{ id: 'history', name: 'ประวัติการเผยแพร่', summary: `${draft.review.number} ฉบับ` }]
            : []),
        ]}
      />
      <div className="min-w-0 space-y-4">
        <div id="status" className="scroll-mt-5">
          <StatusPanel
            draft={draft}
            revisions={revisions}
            headingRef={statusHeading}
            error={publish.error ?? unpublish.error ?? (published ? null : changeOffers.error)}
            isHidden={draft.isRestricted || isInactive}
            canPublish={!isStale && (isDirty || draft.canPublish)}
            isDirty={isDirty}
            isBusy={isBusy}
            onPublish={saveAndPublish}
            onUnpublish={() => {
              resetErrors()
              askUnpublish(draft.review?.status)
            }}
          />
        </div>
        {published && (
          <div id="offers" className="scroll-mt-5">
            <OffersPanel
              productId={id}
              revisionId={published.id}
              headingRef={offersHeading}
              error={changeOffers.error}
              isBusy={isBusy}
              isStale={isStale}
              isDraftDirty={isDirty}
              onDirty={setIsOffersDirty}
              onSave={(offers, onDone) =>
                afterSaving(() =>
                  changeOffers.mutate({ revisionId: published.id, offers }, { onSuccess: onDone }),
                )
              }
            />
          </div>
        )}
        <form
          ref={element}
          noValidate
          aria-label="แก้ไขแบบร่างสินค้า"
          className="min-w-0 space-y-4"
          onSubmit={(event) => {
            event.preventDefault()
            if (!isBusy && isDirty) afterSaving(() => {})
          }}
        >
          <MissingPanel draft={saved} headingRef={missing} onShow={show} />
          <fieldset disabled={isBusy} className="min-w-0 space-y-4">
            {sections.map((section) => (
              <div key={section} id={section} className="scroll-mt-5">
                <Panel
                  title={sectionNames[section]}
                  headingRef={(element) => {
                    headings.current[section] = element
                  }}
                >
                  {body[section]}
                </Panel>
              </div>
            ))}
          </fieldset>
          <SaveBar
            stale={isStale ? productErrors.product_changed : undefined}
            onLoad={load}
            error={save.error}
            texts={productErrors}
            note={
              save.isPending
                ? 'กำลังบันทึก'
                : isDirty
                  ? 'มีการแก้ไขที่ยังไม่ได้บันทึก'
                  : 'บันทึกครบแล้ว ยังไม่มีการแก้ไขใหม่'
            }
          >
            <Button
              type="submit"
              loading={save.isPending}
              disabled={isStale || (isBusy && !save.isPending)}
            >
              บันทึกแบบร่าง
            </Button>
          </SaveBar>
        </form>
        {draft.review && (
          <div id="history" className="scroll-mt-5">
            <RevisionHistory productId={id} query={{ ...history, data: revisions }} />
          </div>
        )}
      </div>
      <ConfirmDialog
        open={!!warning}
        title={
          warning?.isKnown === false ? 'ไม่รู้ว่าจะมีแคมเปญหยุดแสดงหรือไม่' : 'เผยแพร่แล้วแคมเปญจะหยุดแสดง'
        }
        action="ยืนยันเผยแพร่"
        cancel="กลับ"
        loading={publish.isPending}
        onCancel={() => setWarning(undefined)}
        onConfirm={() =>
          warning && publish.mutate(warning.version, { onSettled: () => setWarning(undefined) })
        }
        onClosed={() => statusHeading.current?.focus()}
      >
        <p>
          {warning?.isKnown === false && 'ตอนนี้ตรวจสอบไม่ได้ว่าสินค้านี้อยู่ในแคมเปญที่อนุมัติแล้วหรือไม่ ถ้าอยู่ '}
          แคมเปญที่มีสินค้านี้จะไม่แสดง จนกว่าผู้ดูแลระบบจะอนุมัติอีกครั้ง วันที่เสียไปจะไม่ได้คืน
        </p>
      </ConfirmDialog>
      <ConfirmDialog {...guard.discard} onClosed={focusTop}>
        <p>
          สิ่งที่แก้ไขใน
          {!isOffersDirty ? 'แบบร่างนี้' : isDirty ? 'หน้านี้' : 'ราคาและสถานะขายที่แสดงอยู่'}
          และยังไม่ได้บันทึกจะหายไป
        </p>
      </ConfirmDialog>
    </div>
  )
}

const isField = (name: string) =>
  /^(title|description|claims|notes|tastes|primaryTaste|tags|attributes\.\w+|variants\[\d+\]\.(grams|format|grind|priceThb|availability))$/.test(
    name,
  )
/** The server writes `variants[0].grams`, and the form `variants.0.grams`. */
const toPath = (name: string) => name.replace(/\[(\d+)\]/, '.$1') as FieldPath<DraftValues>

/** What the server says about the saved draft. It says nothing about a review. */
function MissingPanel({
  draft,
  headingRef,
  onShow,
}: {
  draft: Draft
  headingRef: Ref<HTMLHeadingElement>
  onShow: (code: string) => void
}) {
  const state = availabilityState(draft.availability)
  const retired = new Map(draft.retiredTerms.map((term) => [term.field, term.label]))
  return (
    <Panel
      title="ความครบถ้วนของแบบร่าง"
      headingRef={headingRef}
      aside={<Status tone={state.tone}>{state.name}</Status>}
    >
      {draft.missing.length === 0 ? (
        <p>ข้อมูลครบตามรายการแล้ว</p>
      ) : (
        <>
          <p>จากข้อมูลที่บันทึกล่าสุด ยังขาด</p>
          <ul aria-label="ข้อมูลที่ยังขาด" className="flex flex-wrap gap-x-4 gap-y-1">
            {draft.missing.map((code) => (
              <li key={code}>
                <button
                  type="button"
                  className="min-h-9 text-left underline underline-offset-4 pointer-coarse:min-h-11"
                  onClick={() => onShow(code)}
                >
                  {missingItem(code).name}
                  {retired.has(code) && ` (เลือกแทน “${retired.get(code)}” ที่เลิกใช้แล้ว)`}
                </button>
              </li>
            ))}
          </ul>
        </>
      )}
    </Panel>
  )
}
