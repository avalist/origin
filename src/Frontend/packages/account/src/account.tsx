import type { components } from '@origin/api-client'
import { createContext, useContext, type ReactNode } from 'react'

type Schemas = components['schemas']

/** The sign-in and setup calls of one portal. */
export interface AccountApi {
  session: (signal: AbortSignal) => Promise<Schemas['SessionResponse']>
  signIn: (body: { email: string; password: string }) => Promise<unknown>
  verifyCode: (body: { code: string }) => Promise<unknown>
  signInWithRecoveryCode: (body: { code: string }) => Promise<unknown>
  startSetup: (body: { email: string; setupCode: string }) => Promise<unknown>
  enrollment: (signal: AbortSignal) => Promise<Schemas['EnrollmentResponse']>
  completeEnrollment: (body: {
    code: string
    password: string | null
  }) => Promise<Schemas['EnrollmentCompletedResponse']>
  signOut: () => Promise<unknown>
}

/** The words that differ between the portals. */
export interface AccountTexts {
  /** The button that leaves the recovery codes. */
  afterRecoveryCodes: string
  /** Messages for the portal's own error codes. */
  errors?: Record<string, string>
}

interface Account {
  api: AccountApi
  texts: AccountTexts
}

const AccountContext = createContext<Account | undefined>(undefined)

export function AccountProvider({ api, texts, children }: Account & { children: ReactNode }) {
  return <AccountContext value={{ api, texts }}>{children}</AccountContext>
}

export function useAccount() {
  const account = useContext(AccountContext)
  if (!account) throw new Error('AccountProvider is missing.')
  return account
}
