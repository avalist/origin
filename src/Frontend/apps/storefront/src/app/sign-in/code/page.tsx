import type { Metadata } from 'next'
import { CodePage } from '../../../features/sign-in/CodePage'
import { loadSignIn } from '../../../shared/load-consumer'

export const metadata: Metadata = { title: 'กรอกรหัสจากอีเมล' }

export default async function Page({ searchParams }: PageProps<'/sign-in/code'>) {
  const { problem, from } = await searchParams
  return (
    <CodePage
      signIn={await loadSignIn()}
      problem={problem}
      from={from === 'finish' || from === 'email' ? from : undefined}
    />
  )
}
