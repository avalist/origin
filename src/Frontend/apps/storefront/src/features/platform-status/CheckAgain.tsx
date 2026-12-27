'use client'

import { Button, Spinner } from '@origin/ui'
import { useRouter } from 'next/navigation'
import { type ReactNode, useTransition } from 'react'

/** Without JavaScript the form loads the page again. With it, only the data is refreshed and focus is kept. */
export function CheckAgain({ children }: { children: ReactNode }) {
  const router = useRouter()
  const [isChecking, startTransition] = useTransition()

  return (
    <form
      className="flex flex-wrap items-center gap-4"
      onSubmit={(event) => {
        event.preventDefault()
        startTransition(() => router.refresh())
      }}
    >
      <Button type="submit" variant="quiet" loading={isChecking}>
        {children}
      </Button>
      {isChecking && <Spinner>กำลังตรวจสอบระบบ</Spinner>}
    </form>
  )
}
