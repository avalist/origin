import { Alert, Button, Field, Input } from '@origin/ui'
import { problemText } from '../../shared/problems'
import { providerName } from './providers'

/** Shown above a form. What is wrong with an email or a code stands at its field instead. */
export function ProblemAlert({ problem }: { problem: unknown }) {
  const text = problemText(problem)
  return text && problem !== 'email_invalid' && problem !== 'code_invalid' ? (
    <Alert>{text}</Alert>
  ) : null
}

/** Asks for an email to send a code to. */
export const EmailForm = ({
  problem,
  returnTo,
  withProvider = false,
}: {
  problem?: unknown
  returnTo?: string
  withProvider?: boolean
}) => (
  <form action="/sign-in/code/send" method="post" className="space-y-4">
    {returnTo && <input type="hidden" name="return" value={returnTo} />}
    {withProvider && <input type="hidden" name="withProvider" value="1" />}
    <Field
      label="อีเมล"
      error={problem === 'email_invalid' ? problemText('email_invalid') : undefined}
    >
      {(control) => (
        <Input
          {...control}
          type="email"
          name="email"
          autoComplete="email"
          maxLength={254}
          required
        />
      )}
    </Field>
    <Button type="submit" className="w-full">
      ส่งรหัส
    </Button>
  </form>
)

/** Sends a code to an email that is already known. */
export const KnownEmailForm = ({
  email,
  label,
  returnTo,
  withProvider = false,
  isResend = false,
}: {
  email: string
  label: string
  returnTo?: string
  withProvider?: boolean
  isResend?: boolean
}) => (
  <form action="/sign-in/code/send" method="post">
    <input type="hidden" name="email" value={email} />
    {returnTo && <input type="hidden" name="return" value={returnTo} />}
    {withProvider && <input type="hidden" name="withProvider" value="1" />}
    {isResend && <input type="hidden" name="again" value="1" />}
    <Button type="submit" variant={isResend ? 'quiet' : 'primary'} className="w-full">
      {label}
    </Button>
  </form>
)

export const ProviderButtons = ({
  providers,
  returnTo,
}: {
  providers: readonly string[]
  returnTo: string
}) => (
  <form
    action="/sign-in/provider"
    method="post"
    role="group"
    aria-label="เข้าสู่ระบบด้วยบัญชีอื่น"
    className="grid gap-3 min-[26rem]:grid-cols-2"
  >
    <input type="hidden" name="return" value={returnTo} />
    {providers.map((provider) => (
      <Button key={provider} type="submit" variant="quiet" name="provider" value={provider}>
        {providerName(provider)}
      </Button>
    ))}
  </form>
)

/** A form with one button and nothing to fill in. */
export const ActionForm = ({
  action,
  label,
  variant = 'primary',
}: {
  action: string
  label: string
  variant?: 'primary' | 'quiet'
}) => (
  <form action={action} method="post">
    <Button type="submit" variant={variant} className="w-full">
      {label}
    </Button>
  </form>
)

export const textLink =
  'font-medium underline decoration-1 underline-offset-[0.3em] hover:no-underline'
