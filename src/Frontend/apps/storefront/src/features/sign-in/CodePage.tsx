import type { components } from '@origin/api-client'
import { Button, buttonVariants, Field, Input } from '@origin/ui'
import { problemText } from '../../shared/problems'
import { KnownEmailForm, ProblemAlert, textLink } from './forms'
import { SignInFrame } from './SignInFrame'
import { stepPath } from './steps'

/** @param withProvider Whether the email was entered after returning from a provider that is not connected yet. */
export const CodePage = ({
  signIn: { code, canOpenAccount },
  problem,
  withProvider,
}: {
  signIn: components['schemas']['ConsumerSignInResponse']
  problem: unknown
  withProvider: boolean
}) => {
  const emailPage = stepPath(withProvider ? 'finish' : 'start')
  if (!code)
    return (
      <SignInFrame title="รหัสใช้ไม่ได้แล้ว">
        <p>รหัสใช้ได้ 10 นาที ในเบราว์เซอร์ที่ขอรหัส และลองได้ 5 ครั้ง</p>
        <a href={emailPage} className={buttonVariants()}>
          ขอรหัสใหม่
        </a>
      </SignInFrame>
    )

  return (
    <SignInFrame title="กรอกรหัสจากอีเมล">
      <ProblemAlert problem={problem} />
      <p>
        {canOpenAccount ? 'เราส่งรหัส 6 หลักไปที่ ' : 'ตอนนี้ยังเปิดบัญชีใหม่ไม่ได้ เราส่งรหัสแล้วถ้ามีบัญชีที่ใช้ '}
        <strong className="font-semibold">{code.sentTo}</strong> รหัสใช้ได้ 10 นาที
      </p>
      <form action="/sign-in/code/verify" method="post" className="space-y-4">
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
      <KnownEmailForm email={code.sentTo} label="ส่งรหัสใหม่" withProvider={withProvider} isResend />
      <p>
        ไม่เห็นอีเมล ดูในโฟลเดอร์สแปม หรือ{' '}
        <a href={emailPage} className={textLink}>
          ใช้อีเมลอื่น
        </a>
      </p>
    </SignInFrame>
  )
}
