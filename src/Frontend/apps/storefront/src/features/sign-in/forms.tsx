import { Button } from '@origin/ui'
import { sendCodePath } from '../../shared/consumer-forms'
import { providerName } from '../../shared/providers'

/** Sends a code to an email that is already known. */
export const KnownEmailForm = ({
  action = sendCodePath,
  email,
  label,
  returnTo,
  withProvider = false,
  isResend = false,
}: {
  action?: string
  email: string
  label: string
  returnTo?: string
  withProvider?: boolean
  isResend?: boolean
}) => (
  <form action={action} method="post">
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
