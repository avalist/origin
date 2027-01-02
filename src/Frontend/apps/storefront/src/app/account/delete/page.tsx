import type { Metadata } from 'next'
import { DeletedPage, DeletePage } from '../../../features/account/DeletePage'
import { findSession, requireSession } from '../../../shared/load-consumer'

export const metadata: Metadata = { title: 'ลบบัญชี' }

export default async function Page({ searchParams }: PageProps<'/account/delete'>) {
  const { problem, done } = await searchParams
  if (done && !(await findSession())) return <DeletedPage />
  return <DeletePage session={await requireSession('/account/delete', problem)} problem={problem} />
}
