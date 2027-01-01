import { Button, Status } from '@origin/ui'
import { useMemo, type Ref } from 'react'
import { StorefrontFrame } from '../../shared/StorefrontFrame'
import {
  toView,
  withSamples,
  withTemplate,
  type StorefrontValues,
  type TemplateCode,
} from './content-values'
import { templateTexts } from './labels'
import { storefrontKey, type Channel, type Product } from './queries'

/** The templates, each drawn with what this shop already has. */
export function TemplateChoice({
  headingRef,
  codes,
  values,
  current,
  leftOut,
  publicName,
  products,
  channels,
  onChoose,
}: {
  headingRef: Ref<HTMLHeadingElement>
  codes: readonly TemplateCode[]
  values: Omit<StorefrontValues, 'template'>
  /** The template in use. Without one, this is the first choice. */
  current?: TemplateCode
  /** Blocks of an older draft that no template has a place for. */
  leftOut: number
  publicName: string
  products: readonly Product[]
  channels: readonly Channel[]
  onChoose: (template: TemplateCode) => void
}) {
  return (
    <section aria-labelledby="template-choice" className="space-y-5 pb-4">
      <div className="max-w-[60ch] space-y-1">
        <h2 ref={headingRef} id="template-choice" tabIndex={-1}>
          {current ? 'เปลี่ยนแบบหน้าร้าน' : 'เลือกแบบหน้าร้านของคุณ'}
        </h2>
        <p className="text-muted-foreground">
          {current
            ? 'ข้อความและภาพที่ใส่ไว้ยังอยู่ครบ เปลี่ยนเฉพาะลำดับและส่วนที่แสดง'
            : 'เราใส่ชื่อร้าน สินค้า และช่องทางติดต่อให้แล้ว เลือกแบบที่ชอบ แล้วเปลี่ยนภาพกับข้อความเป็นของร้านคุณ'}
        </p>
      </div>
      {leftOut > 0 && (
        <p className="max-w-[70ch] rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
          หน้าร้านเดิมมี {leftOut} ส่วนที่ซ้ำกับส่วนอื่น ซึ่งแบบใหม่จะไม่นำมาใช้ เพราะแต่ละส่วนมีได้อันเดียว
          ของเดิมจะยังอยู่จนกว่าคุณจะกดบันทึก
        </p>
      )}
      <ul className="grid gap-6 lg:grid-cols-3">
        {codes.map((code) => (
          <Template
            key={code}
            code={code}
            isCurrent={code === current}
            {...{ values, publicName, products, channels }}
            onChoose={() => onChoose(code)}
          />
        ))}
      </ul>
      <p className="text-sm text-muted-foreground">
        ภาพและข้อความที่คุณยังไม่ได้ใส่ แสดงเป็นตัวอย่างในหน้านี้เท่านั้น เปลี่ยนแบบภายหลังได้เสมอ
      </p>
    </section>
  )
}

function Template({
  code,
  isCurrent,
  values,
  publicName,
  products,
  channels,
  onChoose,
}: {
  code: TemplateCode
  isCurrent: boolean
  values: Omit<StorefrontValues, 'template'>
  publicName: string
  products: readonly Product[]
  channels: readonly Channel[]
  onChoose: () => void
}) {
  const { name, about } = templateTexts[code]
  const page = useMemo(
    () => ({
      view: toView(
        withSamples(isCurrent ? { ...values, template: code } : withTemplate(values, code)),
        { publicName, products, channels },
      ),
    }),
    [values, code, isCurrent, publicName, products, channels],
  )
  return (
    <li className="flex flex-col items-start gap-3">
      {/* Only to look at. The text and the button below say the same. */}
      <div
        aria-hidden
        inert
        className="h-72 w-full overflow-clip rounded-plate border bg-ivory-cream-floor lg:h-[26rem]"
      >
        <StorefrontFrame
          title="หน้าร้านของคุณ"
          page={page}
          queryKey={storefrontKey}
          device="desktop"
        />
      </div>
      <div className="flex-1 space-y-1">
        <h3 className="flex flex-wrap items-center gap-2 font-semibold">
          {name}
          {isCurrent && <Status tone="ok">ใช้อยู่</Status>}
        </h3>
        <p className="text-muted-foreground">{about}</p>
      </div>
      <Button variant={isCurrent ? 'quiet' : 'primary'} onClick={onChoose}>
        {isCurrent ? 'ใช้แบบเดิมต่อ' : `ใช้แบบ${name}`}
      </Button>
    </li>
  )
}
