import type { Metadata } from 'next'
import { PrivacyPage } from '../../features/privacy/PrivacyPage'
import { loadSignIn } from '../../shared/load-consumer'

export const metadata: Metadata = { title: 'ประกาศความเป็นส่วนตัว' }

export default async function Page() {
  return <PrivacyPage emailCodes={(await loadSignIn()).emailCodes} />
}
