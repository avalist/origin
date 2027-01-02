import type { Metadata } from 'next'
import { cookies, headers } from 'next/headers'
import { pageBefore, returnCookie } from '../../features/sign-in/return-path'
import { SignInPage } from '../../features/sign-in/SignInPage'
import { findSession, loadSignIn } from '../../shared/load-consumer'

export const metadata: Metadata = { title: 'เข้าสู่ระบบ' }

export default async function Page({ searchParams }: PageProps<'/sign-in'>) {
  const { problem, from } = await searchParams
  const [signIn, session] = await Promise.all([loadSignIn(), findSession()])
  const returnTo = pageBefore(
    (await headers()).get('Referer'),
    (await cookies()).get(returnCookie)?.value,
    problem !== undefined,
    from,
  )
  return <SignInPage {...{ signIn, session, problem, returnTo }} />
}
