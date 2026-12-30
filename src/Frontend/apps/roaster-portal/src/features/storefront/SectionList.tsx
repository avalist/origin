import { cn } from 'cn'
import { ChevronDown } from 'lucide-react'
import { useId } from 'react'
import {
  missingIn,
  qualified,
  sectionOf,
  sectionOrder,
  withPart,
  type SectionId,
} from './content-values'
import { paletteName, sectionNames } from './labels'
import type { Channel, Product } from './queries'
import { SectionFields, type SectionProps } from './SectionFields'

/** Everything that can be changed, one part open at a time. */
export function SectionList({
  openId,
  onOpen,
  publicName,
  palettes,
  products,
  channels,
  ...props
}: SectionProps & {
  openId: SectionId | undefined
  onOpen: (id: SectionId | undefined) => void
  publicName: string
  palettes: readonly string[]
  /** Not there while they are unknown. */
  products?: readonly Product[]
  channels?: readonly Channel[]
}) {
  const { values, problems, onChange } = props
  const listId = useId()

  const stateOf = (id: SectionId): { text: string; isWaiting?: boolean } => {
    if (Object.keys(problems).some((field) => sectionOf(field) === id))
      return { text: 'มีจุดที่ต้องแก้ก่อนบันทึก', isWaiting: true }
    if (id === 'colors') return { text: paletteName(values.palette) }
    const part = values.parts[id]
    if (part.isHidden) return { text: 'ซ่อนอยู่ ลูกค้าไม่เห็นส่วนนี้' }
    const missing = missingIn(id, part)
    if (missing) return { text: missing, isWaiting: true }
    if (id === 'products' && products) return countOf('สินค้า', part.productIds, products)
    if (id === 'contact' && channels) return countOf('ช่องทาง', part.channelIds, channels)
    if (id === 'gallery') return { text: `แสดง ${part.images.length} ภาพ` }
    if (id === 'hero' && !values.logoImageId) return { text: 'เพิ่มโลโก้ได้' }
    if (id === 'hero' && !values.bannerImageId) return { text: 'เพิ่มภาพใหญ่ด้านบนได้' }
    return { text: 'แสดงอยู่' }
  }

  return (
    <ul aria-label="ส่วนต่าง ๆ ของหน้าร้าน">
      {sectionOrder(values.template).map((id) => {
        const isOpen = id === openId
        const fieldsId = `${listId}-${id}`
        const { text, isWaiting } = stateOf(id)
        const isHidden = id !== 'colors' && values.parts[id].isHidden
        return (
          <li key={id} data-section={id} className="border-t">
            <div className="flex items-center gap-2 pr-3">
              <button
                type="button"
                aria-expanded={isOpen}
                aria-controls={isOpen ? fieldsId : undefined}
                className="flex min-h-14 min-w-0 flex-1 items-center gap-3 px-4 py-2 text-left -outline-offset-2 hover:bg-foreground/5"
                onClick={() => onOpen(isOpen ? undefined : id)}
              >
                <span className="min-w-0 flex-1">
                  <span className="block font-semibold">{sectionNames[id]}</span>{' '}
                  <span
                    className={cn(
                      'block text-sm',
                      isWaiting ? 'font-medium text-status-wait' : 'text-muted-foreground',
                    )}
                  >
                    {text}
                  </span>
                </span>
                <ChevronDown
                  aria-hidden
                  className={cn(
                    'size-4 shrink-0 text-muted-foreground transition-transform motion-reduce:transition-none',
                    isOpen && 'rotate-180',
                  )}
                />
              </button>
              {id !== 'hero' && id !== 'colors' && (
                <Switch
                  name={`แสดง${sectionNames[id]}ในหน้าร้าน`}
                  isOn={!isHidden}
                  onChange={(isOn) =>
                    onChange((current) => withPart(current, id, { isHidden: !isOn }))
                  }
                />
              )}
            </div>
            {isOpen && (
              <div id={fieldsId} className="space-y-5 px-4 pt-2 pb-5">
                <SectionFields {...props} id={id} publicName={publicName} palettes={palettes} />
              </div>
            )}
          </li>
        )
      })}
    </ul>
  )
}

function countOf(noun: string, chosen: readonly string[], known: readonly { id: string }[]) {
  const shown = qualified(chosen, known).length
  return shown < chosen.length
    ? { text: `มี${noun}ที่ใช้ไม่ได้แล้ว ${chosen.length - shown} รายการ`, isWaiting: true }
    : { text: `แสดง ${shown} จาก ${known.length} รายการ` }
}

function Switch({
  name,
  isOn,
  onChange,
}: {
  name: string
  isOn: boolean
  onChange: (isOn: boolean) => void
}) {
  return (
    <label className="flex min-h-11 shrink-0 cursor-pointer items-center gap-2 text-sm">
      <span aria-hidden className="whitespace-nowrap text-muted-foreground">
        {isOn ? 'แสดง' : 'ซ่อน'}
      </span>
      <input
        type="checkbox"
        role="switch"
        aria-label={name}
        checked={isOn}
        onChange={(event) => onChange(event.target.checked)}
        className="h-6 w-10 cursor-pointer appearance-none rounded-pill border border-input bg-background transition-colors before:m-[0.1875rem] before:block before:size-4 before:rounded-pill before:bg-input before:transition-transform checked:border-primary checked:bg-primary checked:before:translate-x-4 checked:before:bg-background disabled:cursor-not-allowed disabled:opacity-60 motion-reduce:transition-none motion-reduce:before:transition-none"
      />
    </label>
  )
}
