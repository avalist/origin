import { today } from './labels'
import type { ActivityControl, BrandControl, Controls } from './queries'

/** What is saved for an activity or a brand. A brand without a record of its own has neither. */
export type Target = Pick<BrandControl, 'version' | 'approval' | 'pause'>
type State = Pick<Target, 'pause'> & {
  approval: Pick<
    NonNullable<Target['approval']>,
    'environment' | 'recoveryPeriod' | 'endsOn' | 'revokedAt'
  > | null
}

export const noRecord: Target = { version: 0, approval: null, pause: null }

/** The activity itself, or one of its brands. */
export const targetOf = (control: ActivityControl, brandId: string | null): Target =>
  brandId === null
    ? control
    : (control.brands.find((brand) => brand.brandId === brandId) ?? noRecord)

function approvalStatus({ approval }: State, settings: Controls) {
  if (!approval) return 'not_approved'
  if (approval.revokedAt) return 'revoked'
  // An approval does not carry over to another environment, or past a restore.
  if (
    approval.environment !== settings.environment ||
    approval.recoveryPeriod !== settings.recoveryPeriod
  )
    return 'not_approved'
  return approval.endsOn && approval.endsOn < today() ? 'expired' : 'approved'
}

/**
 * Mirrors the server's decision, to show what a change will lead to. A pause of either one wins. Without a pause, an
 * approval of either one is enough. The status that is saved always comes from the server.
 */
export function statusOf(whole: State, brand: State | null, settings: Controls) {
  if (whole.pause || brand?.pause) return 'paused'
  const status = approvalStatus(whole, settings)
  return status === 'approved' || !brand?.approval ? status : approvalStatus(brand, settings)
}
