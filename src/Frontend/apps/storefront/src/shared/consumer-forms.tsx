import { Alert, Button, Field, Input } from '@origin/ui'
import { problemText } from './problems'

/** Sends a code for signing in. */
export const sendCodePath = '/sign-in/code/send'

/** Shown above a form. What is wrong with an email or a code stands at its field instead. */
export function ProblemAlert({ problem }: { problem: unknown }) {
  const text = problemText(problem)
  return text && problem !== 'email_invalid' && problem !== 'code_invalid' ? (
    <Alert>{text}</Alert>
  ) : null
}

/** Asks for an email to send a code to. */
export const EmailForm = ({
  action = sendCodePath,
  label = 'อีเมล',
  problem,
  returnTo,
  withProvider = false,
}: {
  action?: string
  label?: string
  problem?: unknown
  returnTo?: string
  withProvider?: boolean
}) => (
  <form action={action} method="post" className="space-y-4">
    {returnTo && <input type="hidden" name="return" value={returnTo} />}
    {withProvider && <input type="hidden" name="withProvider" value="1" />}
    <Field
      label={label}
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

/** A form with one button and nothing to fill in. */
export const ActionForm = ({
  action,
  label,
  variant = 'primary',
  fields = {},
}: {
  action: string
  label: string
  variant?: 'primary' | 'quiet'
  /** Sent along, without being shown. */
  fields?: Record<string, string>
}) => (
  <form action={action} method="post">
    {Object.entries(fields).map(([name, value]) => (
      <input key={name} type="hidden" name={name} value={value} />
    ))}
    <Button type="submit" variant={variant} className="w-full">
      {label}
    </Button>
  </form>
)

export const textLink =
  'font-medium underline decoration-1 underline-offset-[0.3em] hover:no-underline'
