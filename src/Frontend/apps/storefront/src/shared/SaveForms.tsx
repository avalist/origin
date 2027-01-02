import { Alert, Button, buttonVariants } from '@origin/ui'
import { problemText } from './problems'
import type { SavedState } from './load-saved-state'

const shownProblems: unknown[] = ['saved_limit', 'saving_paused', 'failed']

/** Why the last press of a button did nothing. */
export const SaveProblem = ({ problem }: { problem: unknown }) =>
  shownProblems.includes(problem) ? <Alert>{problemText(problem)}</Alert> : null

/** One button that works without JavaScript. */
export const SaveForm = ({
  action,
  id,
  returnTo,
  label,
  of,
}: {
  action: '/favorites/save' | '/favorites/remove' | '/following/follow' | '/following/unfollow'
  /** Of the product or brand. */
  id: string
  returnTo: string
  label: string
  /** What the button is about, where several with the same label stand on one page. */
  of?: string
}) => (
  <form action={action} method="post">
    <input type="hidden" name="id" value={id} />
    <input type="hidden" name="return" value={returnTo} />
    <Button type="submit" variant="quiet" aria-label={of && `${label} ${of}`}>
      {label}
    </Button>
  </form>
)

/** The sign-in page leads back here by itself. */
const GuestLink = ({ label }: { label: string }) => (
  <a href="/sign-in" className={buttonVariants({ variant: 'quiet' })}>
    {label}
  </a>
)

export const FollowButton = ({
  saved,
  brandId,
  returnTo,
}: {
  saved: SavedState
  brandId: string
  returnTo: string
}) => {
  if (saved.follows)
    return (
      <SaveForm action="/following/unfollow" id={brandId} returnTo={returnTo} label="เลิกติดตาม" />
    )
  const label = 'ติดตามร้านนี้'
  return saved.isGuest ? (
    <GuestLink label={label} />
  ) : (
    <SaveForm action="/following/follow" id={brandId} returnTo={returnTo} label={label} />
  )
}

/** @param canSave A product that is no longer sold can only be removed. */
export const FavoriteButton = ({
  saved,
  productId,
  returnTo,
  canSave,
}: {
  saved: SavedState
  productId: string
  returnTo: string
  canSave: boolean
}) => {
  if (saved.isFavorite)
    return (
      <SaveForm action="/favorites/remove" id={productId} returnTo={returnTo} label="เลิกบันทึก" />
    )
  if (!canSave) return null
  const label = 'บันทึกสินค้านี้'
  return saved.isGuest ? (
    <GuestLink label={label} />
  ) : (
    <SaveForm action="/favorites/save" id={productId} returnTo={returnTo} label={label} />
  )
}
