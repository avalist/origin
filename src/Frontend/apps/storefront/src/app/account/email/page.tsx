import type { Metadata } from 'next'
import { EmailPage } from '../../../features/account/EmailPage'
import { loadSignIn, requireSession } from '../../../shared/load-consumer'

export const metadata: Metadata = { title: 'อีเมลของบัญชี' }

export default async function Page({ searchParams }: PageProps<'/account/email'>) {
  const { problem } = await searchParams
  const [session, { canOpenAccount }] = await Promise.all([
    requireSession('/account/email', problem),
    loadSignIn(),
  ])
  return <EmailPage {...{ session, canOpenAccount, problem }} />
}
