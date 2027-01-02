import type { components } from '@origin/api-client'
import { Button, buttonVariants, Field, Input } from '@origin/ui'
import { ConsumerFrame } from '../../shared/ConsumerFrame'
import { ProblemAlert, textLink } from '../../shared/consumer-forms'
import { problemText } from '../../shared/problems'
import { KnownEmailForm } from './forms'
import { stepPath, type CodeOrigin } from './steps'

/** @param from The page on which the email was entered, unless it was the one for signing in. */
export const CodePage = ({
  signIn: { code, canOpenAccount },
  problem,
  from,
}: {
  signIn: components['schemas']['ConsumerSignInResponse']
  problem: unknown
  from?: CodeOrigin
}) => {
  // The code knows best what it is for. Without one, only the address tells where it was asked for.
  const isEmailChange = code ? code.purpose === 'change_email' : from === 'email'
  const withProvider = !isEmailChange && from === 'finish'
  const emailPage = isEmailChange ? '/account/email' : stepPath(withProvider ? 'finish' : 'start')
  if (!code)
    return (
      <ConsumerFrame title="รหัสใช้ไม่ได้แล้ว">
        <p>รหัสใช้ได้ 10 นาที ในเบราว์เซอร์ที่ขอรหัส และลองได้ 5 ครั้ง</p>
        <a href={emailPage} className={buttonVariants()}>
          ขอรหัสใหม่
        </a>
      </ConsumerFrame>
    )

  return (
    <ConsumerFrame title="กรอกรหัสจากอีเมล">
      <ProblemAlert problem={problem} />
      <p>
        {canOpenAccount || isEmailChange
          ? 'เราส่งรหัส 6 หลักไปที่ '
          : 'ตอนนี้ยังเปิดบัญชีใหม่ไม่ได้ เราส่งรหัสแล้วถ้ามีบัญชีที่ใช้ '}
        <strong className="font-semibold">{code.sentTo}</strong> รหัสใช้ได้ 10 นาที
      </p>
      <form
        action={isEmailChange ? '/account/email/verify' : '/sign-in/code/verify'}
        method="post"
        className="space-y-4"
      >
        {withProvider && <input type="hidden" name="withProvider" value="1" />}
        <Field
          label="รหัส 6 หลัก"
          error={problem === 'code_invalid' ? problemText('code_invalid') : undefined}
        >
          {(control) => (
            <Input
              {...control}
              name="code"
              inputMode="numeric"
              autoComplete="one-time-code"
              // Room for the spaces of a code that is pasted.
              maxLength={12}
              required
              className="text-title tracking-[0.2em]"
            />
          )}
        </Field>
        <Button type="submit" className="w-full">
          ยืนยัน
        </Button>
      </form>
      <KnownEmailForm
        action={isEmailChange ? '/account/email/send' : undefined}
        email={code.sentTo}
        label="ส่งรหัสใหม่"
        withProvider={withProvider}
        isResend
      />
      <p>
        ไม่เห็นอีเมล ดูในโฟลเดอร์สแปม หรือ{' '}
        <a href={emailPage} className={textLink}>
          ใช้อีเมลอื่น
        </a>
      </p>
    </ConsumerFrame>
  )
}
