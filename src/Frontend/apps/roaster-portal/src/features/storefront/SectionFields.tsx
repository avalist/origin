import { LoadState } from '@origin/account'
import { Button, Checkbox, Field, FieldError, Input, Textarea } from '@origin/ui'
import { useQuery, type UseQueryResult } from '@tanstack/react-query'
import { Check, ImageIcon, X } from 'lucide-react'
import { useId, useRef, type ReactNode } from 'react'
import { Link } from 'react-router'
import { useAccess } from '../../shared/access'
import { categoryName, channelTypeName } from '../../shared/labels'
import {
  altLength,
  listLimits,
  qualified,
  textLengths,
  usesImage,
  withPart,
  type PartType,
  type PartValues,
  type Problems,
  type SectionId,
  type StorefrontValues,
} from './content-values'
import { paletteName, storefrontErrors } from './labels'
import { PicturePicker } from './PicturePicker'
import { channelsQuery, productsQuery } from './queries'
import { StorefrontImage } from './StorefrontImage'

export interface SectionProps {
  values: StorefrontValues
  problems: Problems
  /**
   * Every change goes through here, so that each one can be taken back. Changes in a row with the same `field` are one
   * step, such as the typing in one text.
   */
  onChange: (update: (values: StorefrontValues) => StorefrontValues, field?: string) => void
  onPictureDeleted: (imageId: string) => void
}

export function SectionFields({
  id,
  publicName,
  palettes,
  ...props
}: SectionProps & { id: SectionId; publicName: string; palettes: readonly string[] }) {
  switch (id) {
    case 'hero':
      return <HeroFields {...props} publicName={publicName} />
    case 'colors':
      return <PaletteFields {...props} palettes={palettes} />
    case 'story':
      return <StoryFields {...props} />
    case 'gallery':
      return <GalleryFields {...props} />
    case 'products':
      return <ProductFields {...props} />
    case 'contact':
      return <ChannelFields {...props} />
    case 'announcement':
      return (
        <PartText
          {...props}
          type="announcement"
          name="text"
          label="ข้อความ"
          max={textLengths.announcement.text}
          rows={3}
          placeholder="เช่น หยุดส่งของวันที่ 13–15 เมษายน"
          hint="แสดงบนสุดของหน้า"
        />
      )
  }
}

function HeroFields({ publicName, ...props }: SectionProps & { publicName: string }) {
  return (
    <>
      <ThemePicture
        {...props}
        name="logoImageId"
        label="โลโก้"
        hint="JPEG หรือ PNG ไม่เกิน 10 MB"
        size="size-24"
      />
      <ThemePicture
        {...props}
        name="bannerImageId"
        label="ภาพใหญ่ด้านบน"
        hint="ภาพแนวนอนจะพอดีที่สุด"
        size="h-24 w-36"
      />
      <PartText
        {...props}
        type="hero"
        name="heading"
        label="คำทักทาย"
        max={textLengths.hero.heading}
      />
      <PartText
        {...props}
        type="hero"
        name="text"
        label="แนะนำร้านสั้น ๆ (ไม่ใส่ก็ได้)"
        max={textLengths.hero.text}
        rows={3}
        placeholder="เช่น โรงคั่วเล็กในกรุงเทพฯ คั่วสดทุกสัปดาห์"
      />
      <p className="text-sm text-muted-foreground">
        ชื่อร้าน “{publicName}” ผ่านการตรวจแล้ว ถ้าต้องการเปลี่ยน ให้
        <OwnerLink to="/verification">เจ้าของร้านแก้ที่หน้ายืนยันแบรนด์</OwnerLink>
      </p>
    </>
  )
}

/** Only an owner can open these pages, so anyone else gets the words alone. */
const OwnerLink = ({ to, children }: { to: string; children: ReactNode }) =>
  useAccess().data?.role === 'owner' ? (
    <Link to={to} className="underline underline-offset-4">
      {children}
    </Link>
  ) : (
    children
  )

function ThemePicture({
  values,
  problems,
  onChange,
  onPictureDeleted,
  name,
  label,
  hint,
  size,
}: SectionProps & {
  name: 'logoImageId' | 'bannerImageId'
  label: string
  hint: string
  size: string
}) {
  const imageId = values[name]
  return (
    <PictureField
      label={label}
      hint={hint}
      size={size}
      imageId={imageId}
      problem={problems[name]}
      isInPage={(id) => usesImage(values, id)}
      onPick={(id) => onChange((current) => ({ ...current, [name]: id }))}
      onPictureDeleted={onPictureDeleted}
    />
  )
}

/** One picture that can be left out. */
function PictureField({
  label,
  hint,
  size,
  imageId,
  problem,
  onPick,
  onPictureDeleted,
  ...picker
}: {
  label: string
  hint?: string
  size: string
  imageId: string
  problem?: string
  isInPage: (imageId: string) => boolean
  /** Empty when the picture is taken out. */
  onPick: (imageId: string) => void
  onPictureDeleted: (imageId: string) => void
  focusNext?: () => void
}) {
  const errorId = useId()
  return (
    <fieldset
      className="min-w-0"
      data-invalid={problem ? true : undefined}
      aria-describedby={problem ? errorId : undefined}
    >
      <legend className="mb-2 font-medium">{label}</legend>
      <PicturePicker
        {...picker}
        picture={
          imageId ? (
            <StorefrontImage key={imageId} imageId={imageId} name={label} size={size} />
          ) : (
            <div
              className={`grid ${size} shrink-0 place-items-center rounded-thumb border bg-ivory-cream text-muted-foreground`}
            >
              <ImageIcon aria-hidden className="size-5" />
            </div>
          )
        }
        hint={hint}
        context={label}
        action={imageId ? 'เปลี่ยนภาพ' : 'เลือกภาพจากเครื่อง'}
        used={imageId ? [imageId] : []}
        onPick={onPick}
        onClear={imageId ? () => onPick('') : undefined}
        onDeleted={onPictureDeleted}
      />
      {problem && <FieldError id={errorId}>{problem}</FieldError>}
    </fieldset>
  )
}

function PaletteFields({
  values,
  problems,
  onChange,
  palettes,
}: SectionProps & { palettes: readonly string[] }) {
  const name = useId()
  return (
    <fieldset className="min-w-0" aria-describedby={problems.palette ? `${name}-error` : undefined}>
      <legend className="sr-only">สีของร้าน</legend>
      <div className="grid grid-cols-5 gap-2">
        {palettes.map((code) => {
          const isChosen = values.palette === code
          return (
            <label key={code} className="group cursor-pointer text-center">
              <input
                type="radio"
                name={name}
                value={code}
                checked={isChosen}
                aria-invalid={problems.palette ? true : undefined}
                className="peer sr-only"
                onChange={() => onChange((current) => ({ ...current, palette: code }))}
              />
              {/* Shows the colours only. The name says which one it is. */}
              <span
                aria-hidden
                data-palette={code}
                className="mb-1 block overflow-clip rounded-thumb border bg-(--surface) text-(--on) outline-offset-2 peer-checked:outline-2 peer-checked:outline-primary peer-focus-visible:outline-3 peer-focus-visible:outline-foreground"
              >
                <span className="grid h-10 place-items-center">
                  {isChosen && <Check className="size-4" strokeWidth={3} />}
                </span>
                <span className="block h-4 bg-(--floor)" />
              </span>
              <span className={isChosen ? 'font-semibold' : undefined}>{paletteName(code)}</span>
            </label>
          )
        })}
      </div>
      {problems.palette && <FieldError id={`${name}-error`}>{problems.palette}</FieldError>}
    </fieldset>
  )
}

function StoryFields(props: SectionProps) {
  const { values, problems, onChange, onPictureDeleted } = props
  const { imageId } = values.parts.story
  const describe = useRef<HTMLInputElement>(null)
  return (
    <>
      <PartText
        {...props}
        type="story"
        name="heading"
        label="หัวข้อ"
        max={textLengths.story.heading}
        placeholder="เช่น เริ่มจากเครื่องคั่วตัวเดียว"
      />
      <PartText
        {...props}
        type="story"
        name="text"
        label="เรื่องของร้าน"
        max={textLengths.story.text}
        rows={7}
        placeholder="ร้านเริ่มมาอย่างไร ใครเป็นคนคั่ว ใช้เมล็ดจากที่ไหน"
      />
      <PictureField
        label="ภาพประกอบ (ไม่ใส่ก็ได้)"
        size="size-24"
        imageId={imageId}
        problem={problems['story.imageId']}
        isInPage={(id) => usesImage(values, id)}
        // The words describe the picture that was there before.
        onPick={(id) =>
          onChange((current) => withPart(current, 'story', { imageId: id, imageAlt: '' }))
        }
        onPictureDeleted={onPictureDeleted}
        focusNext={() => describe.current?.focus()}
      />
      {imageId && <PartText {...props} {...altText} ref={describe} type="story" name="imageAlt" />}
    </>
  )
}

const altText = {
  label: 'ในภาพมีอะไร',
  max: altLength,
  placeholder: 'เช่น เมล็ดกาแฟในเครื่องคั่ว',
  hint: 'อ่านให้ลูกค้าที่มองไม่เห็นภาพฟัง',
}

function GalleryFields({ values, problems, onChange, onPictureDeleted }: SectionProps) {
  const root = useRef<HTMLFieldSetElement>(null)
  const errorId = useId()
  const { images } = values.parts.gallery
  const { min, max } = listLimits.images
  const problem = problems['gallery.images']
  const change = (update: (images: PartValues['images']) => PartValues['images'], field?: string) =>
    onChange(
      (current) => withPart(current, 'gallery', { images: update(current.parts.gallery.images) }),
      field,
    )
  return (
    <fieldset
      ref={root}
      className="min-w-0 space-y-4"
      data-invalid={problem ? true : undefined}
      aria-describedby={problem ? errorId : undefined}
    >
      <legend className="mb-2 text-muted-foreground">
        ใส่ได้ {min} ถึง {max} ภาพ
      </legend>
      {images.length > 0 && (
        <ol className="space-y-4">
          {images.map(({ imageId, alt }, index) => {
            const field = `gallery.images.${index}`
            return (
              <li key={imageId} className="flex items-start gap-3">
                <StorefrontImage imageId={imageId} name={`ภาพที่ ${index + 1}`} size="size-20" />
                <div className="min-w-0 flex-1 space-y-2">
                  <TextField
                    {...altText}
                    label={`ในภาพที่ ${index + 1} มีอะไร`}
                    value={alt}
                    problem={problems[`${field}.alt`] ?? problems[`${field}.imageId`]}
                    onChange={(next) =>
                      change(
                        (current) =>
                          current.map((image) =>
                            image.imageId === imageId ? { imageId, alt: next } : image,
                          ),
                        `gallery.${imageId}`,
                      )
                    }
                  />
                  <Button
                    variant="quiet"
                    size="small"
                    aria-label={`เอาภาพที่ ${index + 1} ออก`}
                    onClick={() => {
                      change((current) => current.filter((image) => image.imageId !== imageId))
                      root.current?.querySelector<HTMLElement>('[data-add] button')?.focus()
                    }}
                  >
                    <X />
                    เอาออก
                  </Button>
                </div>
              </li>
            )
          })}
        </ol>
      )}
      <div data-add>
        <PicturePicker
          context="ภาพบรรยากาศ"
          action="เพิ่มภาพจากเครื่อง"
          used={images.map(({ imageId }) => imageId)}
          full={images.length >= max ? `ครบ ${max} ภาพแล้ว เอาภาพอื่นออกก่อนจึงจะเพิ่มได้` : undefined}
          isInPage={(id) => usesImage(values, id)}
          onPick={(imageId) =>
            change((current) =>
              current.length >= max || current.some((image) => image.imageId === imageId)
                ? current
                : [...current, { imageId, alt: '' }],
            )
          }
          onDeleted={onPictureDeleted}
          focusNext={() =>
            [...root.current!.querySelectorAll<HTMLElement>('ol input')].at(-1)?.focus()
          }
        />
      </div>
      {problem && <FieldError id={errorId}>{problem}</FieldError>}
    </fieldset>
  )
}

function ProductFields(props: SectionProps) {
  const canManage = useAccess().data?.rights.includes('products.manage')
  return (
    <ReferenceChecks
      {...props}
      type="products"
      name="productIds"
      noun="สินค้า"
      query={useQuery(productsQuery)}
      intro="รายการนี้มีเฉพาะสินค้าที่เผยแพร่แล้ว ถ้ายังไม่อยากแสดงตัวไหน ให้เอาเครื่องหมายออก"
      none={
        <>
          ยังไม่มีสินค้าที่เผยแพร่{' '}
          {canManage && (
            <Link to="/products" className="underline underline-offset-4">
              ไปที่หน้าสินค้า
            </Link>
          )}
        </>
      }
      describe={({ id, title, category, hasCover }) => ({
        title,
        note: categoryName(category),
        picture: hasCover ? (
          <img
            src={`/api/v1/brand/storefront/products/${id}/cover`}
            alt=""
            loading="lazy"
            className="h-11 w-9 shrink-0 object-contain"
          />
        ) : (
          <span className="w-9 shrink-0" />
        ),
      })}
    />
  )
}

const ChannelFields = (props: SectionProps) => (
  <ReferenceChecks
    {...props}
    type="contact"
    name="channelIds"
    noun="ช่องทาง"
    query={useQuery(channelsQuery)}
    intro="รายการนี้มีเฉพาะช่องทางที่ใช้งานได้ ช่องทางที่รอการตรวจสอบหรือไม่ผ่านจะไม่แสดง"
    none={
      <>
        ยังไม่มีช่องทางที่ใช้งานได้ <OwnerLink to="/channels">เจ้าของร้านเพิ่มได้ที่หน้าช่องทาง</OwnerLink>
      </>
    }
    describe={({ type, address }) => ({ title: channelTypeName(type), note: address })}
  />
)

/** Products or channels to show. Those chosen earlier keep their order on the page, and a new one goes last. */
function ReferenceChecks<Item extends { id: string }>({
  values,
  problems,
  onChange,
  type,
  name,
  noun,
  query,
  intro,
  none,
  describe,
}: SectionProps & {
  type: PartType
  name: 'productIds' | 'channelIds'
  noun: string
  query: UseQueryResult<Item[]>
  intro: string
  /** What to say when nothing qualifies. */
  none: ReactNode
  describe: (item: Item) => { title: string; note: string; picture?: ReactNode }
}) {
  const errorId = useId()
  const root = useRef<HTMLFieldSetElement>(null)
  const items = query.data
  const chosen = values.parts[type][name]
  const max = listLimits[name]
  const problem = problems[`${type}.${name}`]
  const gone = items ? chosen.filter((id) => !items.some((item) => item.id === id)) : []
  const change = (update: (ids: string[]) => string[]) =>
    onChange((current) => withPart(current, type, { [name]: update(current.parts[type][name]) }))
  return (
    <fieldset
      ref={root}
      tabIndex={-1}
      className="min-w-0 space-y-3 outline-none"
      data-invalid={problem ? true : undefined}
      aria-describedby={problem ? errorId : undefined}
    >
      <legend className="sr-only">{noun}ที่แสดง</legend>
      {gone.length > 0 && (
        <div className="flex flex-wrap items-center gap-2 rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
          <p className="min-w-0 flex-1 basis-48">
            มี{noun} {gone.length} รายการที่เลือกไว้แต่ตอนนี้ใช้ไม่ได้แล้ว หน้าร้านจึงไม่แสดง
          </p>
          <Button
            variant="quiet"
            size="small"
            aria-label={`เอา${noun}ที่ใช้ไม่ได้ออก`}
            onClick={() => {
              change((ids) => ids.filter((id) => !gone.includes(id)))
              root.current?.focus()
            }}
          >
            เอาออก
          </Button>
        </div>
      )}
      <LoadState query={query} loading={`กำลังโหลด${noun}`} texts={storefrontErrors} />
      {items?.length === 0 && <p className="text-muted-foreground">{none}</p>}
      {!!items?.length && (
        <>
          <p className="text-muted-foreground">{intro}</p>
          <p className="text-sm">
            แสดง {qualified(chosen, items).length} จาก {items.length} รายการ
            {chosen.length >= max && items.length > max && (
              <> ครบ {max} รายการแล้ว เอาเครื่องหมายอื่นออกก่อนจึงจะเพิ่มได้</>
            )}
          </p>
          <ul className="divide-y">
            {items.map((item) => {
              const { title, note, picture } = describe(item)
              const isChosen = chosen.includes(item.id)
              return (
                <li key={item.id}>
                  <label className="flex min-h-13 cursor-pointer items-center gap-3 py-1.5">
                    <Checkbox
                      checked={isChosen}
                      disabled={!isChosen && chosen.length >= max}
                      onCheckedChange={(checked) =>
                        change((ids) => {
                          const others = ids.filter((id) => id !== item.id)
                          return checked === true ? [...others, item.id] : others
                        })
                      }
                    />
                    {picture}
                    <span className="min-w-0 wrap-anywhere">
                      <span className="block font-medium">{title}</span>{' '}
                      <span className="block text-sm text-muted-foreground">{note}</span>
                    </span>
                  </label>
                </li>
              )
            })}
          </ul>
        </>
      )}
      {problem && <FieldError id={errorId}>{problem}</FieldError>}
    </fieldset>
  )
}

function PartText({
  values,
  problems,
  onChange,
  type,
  name,
  ...field
}: SectionProps & { type: PartType; name: 'heading' | 'text' | 'imageAlt' } & Omit<
    TextFieldProps,
    'value' | 'problem' | 'onChange'
  >) {
  const path = `${type}.${name}`
  return (
    <TextField
      {...field}
      value={values.parts[type][name]}
      problem={problems[path]}
      onChange={(text) => onChange((current) => withPart(current, type, { [name]: text }), path)}
    />
  )
}

interface TextFieldProps {
  ref?: React.Ref<HTMLInputElement>
  label: string
  value: string
  max: number
  /** Only a text with lines has them. */
  rows?: number
  placeholder?: string
  hint?: string
  problem?: string
  onChange: (value: string) => void
}

function TextField({
  ref,
  label,
  value,
  max,
  rows,
  placeholder,
  hint,
  problem,
  onChange,
}: TextFieldProps) {
  const hintId = useId()
  return (
    <Field label={label} error={problem}>
      {(control) => {
        const props = {
          ...control,
          'aria-describedby':
            [hint && hintId, control['aria-describedby']].filter(Boolean).join(' ') || undefined,
          value,
          placeholder,
          onChange: (event: { target: { value: string } }) => onChange(event.target.value),
        }
        return (
          <>
            {rows ? (
              <Textarea {...props} rows={rows} className="block rounded-thumb" />
            ) : (
              <Input {...props} ref={ref} autoComplete="off" />
            )}
            <div className="mt-1 flex justify-between gap-4 text-sm text-muted-foreground">
              <span id={hintId}>{hint}</span>
              {/* Going over the limit is told as a problem of the field. */}
              <span aria-hidden className="tabular-nums">
                {value.trim().length}/{max}
              </span>
            </div>
          </>
        )
      }}
    </Field>
  )
}
