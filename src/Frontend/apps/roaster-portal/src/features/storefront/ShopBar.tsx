import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError, ProblemDetailsError } from '@origin/api-client'
import { Button, buttonVariants, ConfirmDialog, Field, Input, Status } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ExternalLink, RefreshCw, Send } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { api } from '../../shared/api'
import {
  addressErrors,
  addressRule,
  publicationFailures,
  publicationState,
  publishErrors,
  storefrontErrors,
} from './labels'
import { addressQuery, draftQuery, isSeen, type ShopAddress, type StorefrontDraft } from './queries'

/** The address of the shop, where publishing stands, and the way to publish the saved version. */
export function ShopBar({
  draft,
  canPublish,
  isDirty,
  watch,
}: {
  draft: StorefrontDraft
  /** Whether the saved version is the one that the person sees. */
  canPublish: boolean
  isDirty: boolean
  /** Whether the page still asks for the result of a request that waits. */
  watch: { isOn: boolean; start: () => void }
}) {
  const client = useQueryClient()
  const query = useQuery(addressQuery)
  const address = query.data
  const state = useRef<HTMLDivElement>(null)
  const hasPressed = useRef(false)

  const publish = useMutation({
    mutationFn: (version: number) =>
      api.post('/api/v1/brand/storefront/publications', { body: { version } }),
    onSuccess: async () => {
      await client.cancelQueries({ queryKey: draftQuery.queryKey })
      client.setQueryData(
        draftQuery.queryKey,
        (now) => now && { ...now, publicationStatus: 'pending', publicationFailure: null },
      )
      watch.start()
    },
    // The request may have arrived although no answer did, or someone else saved a newer version.
    onError: () => client.invalidateQueries({ queryKey: draftQuery.queryKey }),
  })

  const { version, acknowledgedVersion, publicationStatus } = draft
  const isWaiting = publicationStatus === 'pending'
  const isFailed = publicationStatus === 'failed'
  const isCurrent = acknowledgedVersion === version && !isFailed && !isWaiting
  const error = publish.variables === version && !isWaiting && !isCurrent ? publish.error : null

  // The button that was pressed is gone once the version is published.
  useEffect(() => {
    if (isWaiting || !hasPressed.current) return
    hasPressed.current = false
    if (document.activeElement === document.body) state.current?.focus()
  }, [isWaiting])

  const { tone, name } = publicationState(draft)
  const details = [
    isFailed &&
      (publicationFailures[draft.publicationFailure ?? ''] ??
        'ลองเผยแพร่อีกครั้ง หากยังไม่ได้ กรุณาติดต่อผู้ดูแลระบบ'),
    (isWaiting || isFailed) && acknowledgedVersion !== null && 'ฉบับที่เผยแพร่ก่อนหน้านี้ยังคงเดิม',
    !isWaiting &&
      !isFailed &&
      acknowledgedVersion !== null &&
      !isCurrent &&
      'มีการแก้ไขที่บันทึกแล้วแต่ยังไม่ได้เผยแพร่',
    isWaiting && !watch.isOn && 'ใช้เวลานานกว่าปกติ',
  ].filter((text) => !!text)

  return (
    <section
      aria-label="ที่อยู่ร้านและการเผยแพร่"
      className="mb-4 space-y-3 rounded-plate border bg-background p-4"
    >
      <div className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3">
        <div ref={state} tabIndex={-1} className="min-w-0 space-y-1">
          {address?.slug && (
            <p className="font-medium wrap-anywhere">{address.url ?? `/${address.slug}`}</p>
          )}
          <p role="status">
            <Status tone={tone}>{name}</Status> {details.join(' ')}
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          {isWaiting && !watch.isOn && (
            <Button
              variant="quiet"
              onClick={() => {
                watch.start()
                void client.invalidateQueries({ queryKey: draftQuery.queryKey })
              }}
            >
              <RefreshCw />
              ตรวจอีกครั้ง
            </Button>
          )}
          {address?.url && isSeen(draft, address) && (
            <a
              href={address.url}
              target="_blank"
              rel="noopener noreferrer"
              className={buttonVariants({ variant: 'quiet' })}
            >
              <ExternalLink />
              ดูหน้าร้าน
              <span className="sr-only"> (เปิดในแท็บใหม่)</span>
            </a>
          )}
          {address?.slug && !isCurrent && (
            <Button
              loading={publish.isPending || isWaiting}
              disabled={!publish.isPending && !isWaiting && !canPublish}
              onClick={() => {
                hasPressed.current = true
                publish.mutate(version)
              }}
            >
              <Send />
              เผยแพร่หน้าร้าน
            </Button>
          )}
        </div>
      </div>
      {address?.slug && !isCurrent && !isWaiting && isDirty && (
        <p className="text-sm text-muted-foreground">บันทึกการแก้ไขก่อน จึงจะเผยแพร่ได้</p>
      )}
      <ErrorAlert
        error={error}
        texts={publishErrors}
        hint={
          error instanceof ApiConnectionError
            ? 'รายการอาจสำเร็จแล้ว ดูสถานะล่าสุดก่อนลองอีกครั้ง'
            : undefined
        }
      />
      <LoadState query={query} loading="กำลังโหลดที่อยู่ร้าน" texts={storefrontErrors} />
      {address && <AddressChoice address={address} onChosen={() => state.current?.focus()} />}
    </section>
  )
}

/** Shows nothing once the address is chosen, because nobody can change it. */
function AddressChoice({ address, onChosen }: { address: ShopAddress; onChosen: () => void }) {
  const client = useQueryClient()
  const input = useRef<HTMLInputElement>(null)
  const [text, setText] = useState('')
  const [problem, setProblem] = useState<string>()
  const [isAsking, setIsAsking] = useState(false)
  const slug = text.trim().toLowerCase()
  const start = `${address.origin ?? ''}/`

  const choose = useMutation({
    mutationFn: () => api.put('/api/v1/brand/shop-address', { body: { slug } }),
    onSuccess: async () => {
      await client.invalidateQueries({ queryKey: addressQuery.queryKey })
      setIsAsking(false)
    },
    onError: (error) => {
      const refused = refusedAddress(error)
      if (refused) {
        setProblem(refused)
        setIsAsking(false)
      }
      // It may have been stored although no answer arrived, or another person chose it.
      void client.invalidateQueries({ queryKey: addressQuery.queryKey })
    },
  })

  return (
    <>
      {!address.slug &&
        (address.canChoose ? (
          <form
            noValidate
            className="space-y-3 border-t pt-3"
            onSubmit={(event) => {
              event.preventDefault()
              choose.reset()
              if (addressRule.test(slug)) {
                setProblem(undefined)
                setIsAsking(true)
              } else {
                setProblem(addressErrors.shop_slug_invalid)
                input.current?.focus()
              }
            }}
          >
            <p>เลือกที่อยู่ร้านก่อน จึงจะเผยแพร่หน้าร้านได้</p>
            <Field label="ที่อยู่ร้าน" error={problem}>
              {(control) => (
                <div className="flex flex-wrap items-center gap-2">
                  <span className="text-muted-foreground wrap-anywhere">{start}</span>
                  <Input
                    {...control}
                    ref={input}
                    className="w-64 max-w-full"
                    autoCapitalize="none"
                    autoComplete="off"
                    spellCheck={false}
                    value={text}
                    onChange={(event) => {
                      setText(event.target.value)
                      setProblem(undefined)
                    }}
                  />
                  <Button type="submit">เลือกที่อยู่นี้</Button>
                </div>
              )}
            </Field>
            <p className="text-sm text-muted-foreground">
              ใช้ a-z ตัวเลข และขีดกลาง 3 ถึง 40 ตัว เลือกแล้วเปลี่ยนไม่ได้
            </p>
          </form>
        ) : (
          <p>เจ้าของแบรนด์ต้องเลือกที่อยู่ร้านก่อน จึงจะเผยแพร่หน้าร้านได้</p>
        ))}
      <ConfirmDialog
        open={isAsking}
        title="ใช้ที่อยู่ร้านนี้ถาวรใช่ไหม"
        action="ยืนยันที่อยู่นี้"
        cancel="กลับไปแก้"
        loading={choose.isPending}
        onCancel={() => setIsAsking(false)}
        onConfirm={() => choose.mutate()}
        onClosed={() => (input.current ? input.current.focus() : onChosen())}
      >
        <p className="font-medium wrap-anywhere">
          {start}
          {slug}
        </p>
        <p>เมื่อยืนยันแล้วจะเปลี่ยนที่อยู่ไม่ได้อีก ตรวจตัวสะกดให้ถูกต้องก่อน</p>
        <ErrorAlert error={choose.error} texts={addressErrors} />
      </ConfirmDialog>
    </>
  )
}

/** What to say at the field, or undefined if another address would not help. */
function refusedAddress(error: Error) {
  if (!(error instanceof ProblemDetailsError)) return undefined
  const code = error.fieldErrors.slug?.[0]?.code ?? error.code
  return ['shop_slug_invalid', 'shop_slug_reserved', 'shop_slug_taken'].includes(code)
    ? addressErrors[code]
    : undefined
}
