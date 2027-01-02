import type { Metadata } from 'next'
import { AccountPage } from '../../features/account/AccountPage'
import { loadSignIn, requireSession } from '../../shared/load-consumer'

export const metadata: Metadata = { title: 'บัญชีของฉัน' }

export default async function Page({ searchParams }: PageProps<'/account'>) {
  const { problem, done } = await searchParams
  const [session, signIn] = await Promise.all([requireSession('/account', problem), loadSignIn()])
  return <AccountPage {...{ session, signIn, problem, done }} />
}
