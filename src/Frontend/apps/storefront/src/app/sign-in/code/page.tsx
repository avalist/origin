import type { Metadata } from 'next'
import { redirect } from 'next/navigation'
import { CodePage } from '../../../features/sign-in/CodePage'
import { stepPath } from '../../../features/sign-in/steps'
import { loadSignIn } from '../../../shared/load-consumer'
import { isProblemCode } from '../../../shared/problems'

export const metadata: Metadata = { title: 'กรอกรหัสจากอีเมล' }

export default async function Page({ searchParams }: PageProps<'/sign-in/code'>) {
  const { problem, from } = await searchParams
  const signIn = await loadSignIn()
  if (!signIn.emailCodes) redirect(stepPath('start', isProblemCode(problem) ? problem : undefined))
  return (
    <CodePage
      signIn={signIn}
      problem={problem}
      from={from === 'finish' || from === 'email' ? from : undefined}
    />
  )
}
