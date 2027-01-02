import type { Metadata } from 'next'
import { redirect } from 'next/navigation'
import { FinishPage } from '../../../features/sign-in/FinishPage'
import { stepPath } from '../../../features/sign-in/steps'
import { findSession, loadSignIn } from '../../../shared/load-consumer'

export const metadata: Metadata = { title: 'เข้าสู่ระบบ' }

export default async function Page({ searchParams }: PageProps<'/sign-in/finish'>) {
  const { problem } = await searchParams
  const [{ pendingProvider, canOpenAccount, emailCodes }, session] = await Promise.all([
    loadSignIn(),
    findSession(),
  ])
  if (!pendingProvider) redirect(stepPath('start', 'provider_attempt_ended'))
  return (
    <FinishPage pending={pendingProvider} {...{ canOpenAccount, emailCodes, session, problem }} />
  )
}
