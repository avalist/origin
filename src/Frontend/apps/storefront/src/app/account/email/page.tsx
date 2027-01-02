import type { Metadata } from 'next'
import { redirect } from 'next/navigation'
import { EmailPage } from '../../../features/account/EmailPage'
import { refusedAt } from '../../../shared/account-pages'
import { loadSignIn, requireSession } from '../../../shared/load-consumer'
import { isProblemCode } from '../../../shared/problems'

export const metadata: Metadata = { title: 'อีเมลของบัญชี' }

export default async function Page({ searchParams }: PageProps<'/account/email'>) {
  const { problem } = await searchParams
  const [session, { canOpenAccount }] = await Promise.all([
    requireSession('/account/email', problem),
    loadSignIn(),
  ])
  if (!session.emailCodes)
    redirect(isProblemCode(problem) ? refusedAt('/account')(problem) : '/account')
  return <EmailPage {...{ session, canOpenAccount, problem }} />
}
