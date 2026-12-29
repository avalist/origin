import { Button, buttonVariants, Checkbox } from '@origin/ui'
import { Copy, Download } from 'lucide-react'
import { useState } from 'react'
import { useAccount } from './account'
import { Page } from './Page'

/** Shows the codes the one time the server returns them. */
export function RecoveryCodes({ codes, onSaved }: { codes: string[]; onSaved: () => void }) {
  const { texts } = useAccount()
  const [copy, setCopy] = useState<'copied' | 'failed'>()
  const [saved, setSaved] = useState(false)
  const text = codes.join('\n')

  return (
    <Page title="รหัสกู้คืน">
      <p>เก็บรหัสเหล่านี้ไว้ในที่ปลอดภัย ใช้เมื่อเข้าแอปยืนยันตัวตนไม่ได้ รหัสละครั้งเดียว และจะไม่แสดงอีก</p>
      <ul aria-label="รหัสกู้คืน" className="grid gap-1 font-mono sm:grid-cols-2">
        {codes.map((code) => (
          <li key={code}>{code}</li>
        ))}
      </ul>
      <div className="flex flex-wrap gap-3">
        <Button
          variant="quiet"
          onClick={() =>
            void navigator.clipboard.writeText(text).then(
              () => setCopy('copied'),
              () => setCopy('failed'),
            )
          }
        >
          <Copy />
          คัดลอก
        </Button>
        <a
          className={buttonVariants({ variant: 'quiet' })}
          href={`data:text/plain;charset=utf-8,${encodeURIComponent(text)}`}
          download="coffee-collective-recovery-codes.txt"
        >
          <Download />
          ดาวน์โหลด
        </a>
      </div>
      <p role="status">
        {copy === 'copied' && 'คัดลอกแล้ว'}
        {copy === 'failed' && 'คัดลอกไม่ได้ ให้ดาวน์โหลดหรือจดรหัสแทน'}
      </p>
      <label className="flex min-h-12 items-center gap-3">
        <Checkbox checked={saved} onCheckedChange={(checked) => setSaved(checked === true)} />
        ฉันบันทึกรหัสกู้คืนแล้ว
      </label>
      <Button disabled={!saved} onClick={onSaved}>
        {texts.afterRecoveryCodes}
      </Button>
    </Page>
  )
}
