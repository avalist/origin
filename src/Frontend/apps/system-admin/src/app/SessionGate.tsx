import { Button, Spinner } from '@origin/ui'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { SecondFactor } from '../features/session/SecondFactor'
import { SignInForm } from '../features/session/SignInForm'
import { Enrollment } from '../features/setup/Enrollment'
import { RecoveryCodes } from '../features/setup/RecoveryCodes'
import { SetupCodeForm } from '../features/setup/SetupCodeForm'
import { StageControls } from '../features/stage-controls/StageControls'
import { EndSessionButton } from '../shared/EndSessionButton'
import { ErrorAlert } from '../shared/ErrorAlert'
import { advanceSession, useSession } from '../shared/session'
import { AppLayout } from './AppLayout'
import { HomePage } from './HomePage'
import { NotFoundPage } from './NotFoundPage'

/** Shows only what the session's current step allows. The server enforces the same, so this grants nothing. */
export function SessionGate() {
  const client = useQueryClient()
  const session = useSession()
  // Held only in memory, above the step, so that a refresh of the session cannot take them off the screen.
  const [recoveryCodes, setRecoveryCodes] = useState<string[]>()
  const current = session.data

  if (recoveryCodes && current?.signedOut) setRecoveryCodes(undefined)

  if (!current) {
    return (
      <AppLayout>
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
      </AppLayout>
    )
  }

  if (current.signedOut) {
    return (
      <AppLayout>
        <Routes>
          <Route path="setup" element={<SetupCodeForm />} />
          <Route path="*" element={<SignInForm expired={current.expired} />} />
        </Routes>
      </AppLayout>
    )
  }

  if (recoveryCodes) {
    return (
      <AppLayout>
        <RecoveryCodes codes={recoveryCodes} onSaved={() => setRecoveryCodes(undefined)} />
      </AppLayout>
    )
  }

  if (current.stage === 'active') {
    return (
      <Routes>
        <Route
          element={
            <AppLayout
              account={
                <>
                  <span className="break-all">{current.email}</span>
                  <EndSessionButton>ออกจากระบบ</EndSessionButton>
                </>
              }
            />
          }
        >
          <Route index element={<HomePage />} />
          <Route path="stage-controls" element={<StageControls />} />
          <Route path="setup" element={<Navigate to="/" replace />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    )
  }

  return (
    <AppLayout>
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
    </AppLayout>
  )
}
