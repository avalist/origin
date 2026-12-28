import { Button, Spinner } from '@origin/ui'
import { useQueryClient } from '@tanstack/react-query'
import { useState, type ComponentType, type ReactNode } from 'react'
import { Route, Routes } from 'react-router'
import { Enrollment } from './Enrollment'
import { ErrorAlert } from './ErrorAlert'
import { RecoveryCodes } from './RecoveryCodes'
import { SecondFactor } from './SecondFactor'
import { advanceSession, useSession, type Session } from './session'
import { SetupCodeForm } from './SetupCodeForm'
import { SignInForm } from './SignInForm'

type SignedIn = Extract<Session, { signedOut: false }>

/** Shows only what the session's current step allows. The server enforces the same, so this grants nothing. */
export function SessionGate({
  layout: Layout,
  signedOutRoutes,
  children,
}: {
  /** The portal's frame around every step before the session is active. */
  layout: ComponentType<{ children: ReactNode }>
  /** The portal's own `<Route>`s for a visitor who is not signed in. */
  signedOutRoutes?: ReactNode
  children: (session: SignedIn) => ReactNode
}) {
  const client = useQueryClient()
  const session = useSession()
  // Held only in memory, above the step, so that a refresh of the session cannot take them off the screen.
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>()
  const current = session.data

  if (recoveryCodes && current?.signedOut) setRecoveryCodes(undefined)

  if (!current) {
    return (
      <Layout>
        {session.isError ? (
          <div className="space-y-4">
            <ErrorAlert error={session.error} />
            <Button loading={session.isFetching} onClick={() => void session.refetch()}>
              ลองอีกครั้ง
            </Button>
          </div>
        ) : (
          <Spinner>กำลังตรวจสอบการเข้าสู่ระบบ</Spinner>
        )}
      </Layout>
    )
  }

  if (current.signedOut) {
    return (
      <Layout>
        <Routes>
          {signedOutRoutes}
          <Route path="setup" element={<SetupCodeForm />} />
          <Route path="*" element={<SignInForm expired={current.expired} />} />
        </Routes>
      </Layout>
    )
  }

  if (recoveryCodes) {
    return (
      <Layout>
        <RecoveryCodes codes={recoveryCodes} onSaved={() => setRecoveryCodes(undefined)} />
      </Layout>
    )
  }

  if (current.stage === 'active') return children(current)

  return (
    <Layout>
      {current.stage === 'mfa_required' ? (
        <SecondFactor />
      ) : (
        <Enrollment
          onEnrolled={({ stage, recoveryCodes }) => {
            setRecoveryCodes(recoveryCodes)
            void advanceSession(client, stage)
          }}
        />
      )}
    </Layout>
  )
}
