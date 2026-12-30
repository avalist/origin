import { Button, Field, FieldError, Input, Textarea } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Trash2 } from 'lucide-react'
import { useId } from 'react'
import { Controller, useWatch, type UseFormReturn } from 'react-hook-form'
import { categoryName, channelTypeName } from '../../shared/labels'
import { MoveButtons, moveItem, useMoves } from '../../shared/moves'
import { listLimits, type BlockValues, type StorefrontValues } from './content-values'
import { ImageChoice, imageName, ImagePicker } from './ImageChoice'
import { channelsQuery, libraryQuery, productsQuery } from './queries'
import { ReferenceList } from './ReferenceList'
import { StorefrontImage } from './StorefrontImage'

interface FieldsProps {
  form: UseFormReturn<StorefrontValues>
  index: number
}

/** The fields of one block. Give it a new key when the block moves, because the names of its fields hold its place. */
export function BlockFields({ form, index, type }: FieldsProps & { type: string }) {
  switch (type) {
    case 'hero':
      return (
        <>
          <TextField form={form} index={index} name="heading" label="หัวเรื่อง" />
          <TextField form={form} index={index} name="text" label="ข้อความ (ไม่บังคับ)" rows={3} />
        </>
      )
    case 'story':
      return (
        <>
          <TextField form={form} index={index} name="heading" label="หัวเรื่อง" />
          <TextField form={form} index={index} name="text" label="ข้อความ" rows={8} />
          <StoryImage form={form} index={index} />
        </>
      )
    case 'gallery':
      return (
        <>
          <TextField form={form} index={index} name="heading" label="หัวเรื่อง (ไม่บังคับ)" />
          <Controller
            control={form.control}
            name={`blocks.${index}.images`}
            render={({ field }) => (
              <GalleryImages
                form={form}
                index={index}
                value={field.value}
                onChange={field.onChange}
              />
            )}
          />
        </>
      )
    case 'products':
      return (
        <>
          <TextField form={form} index={index} name="heading" label="หัวเรื่อง (ไม่บังคับ)" />
          <Products form={form} index={index} />
        </>
      )
    case 'announcement':
      return <TextField form={form} index={index} name="text" label="ข้อความประกาศ" rows={3} />
    case 'contact':
      return (
        <>
          <TextField form={form} index={index} name="heading" label="หัวเรื่อง (ไม่บังคับ)" />
          <Channels form={form} index={index} />
        </>
      )
    default:
      return <p>พอร์ทัลรุ่นนี้ยังแก้ไขบล็อกชนิดนี้ไม่ได้ โหลดหน้านี้ใหม่แล้วลองอีกครั้ง</p>
  }
}

function TextField({
  form,
  index,
  name,
  label,
  rows,
}: FieldsProps & {
  name: 'heading' | 'text' | 'imageAlt'
  label: string
  /** Only a text with lines has them. */
  rows?: number
}) {
  const field = form.register(`blocks.${index}.${name}`)
  return (
    <Field label={label} error={form.formState.errors.blocks?.[index]?.[name]?.message}>
      {(control) =>
        rows ? (
          <Textarea {...control} {...field} rows={rows} />
        ) : (
          <Input {...control} {...field} autoComplete="off" />
        )
      }
    </Field>
  )
}

const altLabel = 'คำอธิบายภาพ สำหรับผู้ที่มองไม่เห็นภาพ'

function StoryImage({ form, index }: FieldsProps) {
  const imageId = useWatch({ control: form.control, name: `blocks.${index}.imageId` })
  return (
    <>
      <Controller
        control={form.control}
        name={`blocks.${index}.imageId`}
        render={({ field, fieldState }) => (
          <ImageChoice
            label="ภาพประกอบ (ไม่บังคับ)"
            value={field.value}
            error={fieldState.error?.message}
            onChange={field.onChange}
          />
        )}
      />
      {imageId && <TextField form={form} index={index} name="imageAlt" label={altLabel} />}
    </>
  )
}

function GalleryImages({
  form,
  index,
  value,
  onChange,
}: FieldsProps & {
  value: BlockValues['images']
  onChange: (images: BlockValues['images']) => void
}) {
  const errorId = useId()
  const library = useQuery(libraryQuery).data?.images
  const errors = form.formState.errors.blocks?.[index]?.images
  const { min, max } = listLimits.images
  const ids = value.map(({ imageId }) => imageId)
  const { list, announcement, move } = useMoves(ids, 'ภาพ', (from, to) =>
    onChange(moveItem(value, from, to)),
  )
  return (
    <fieldset
      className="min-w-0 space-y-3"
      data-invalid={errors?.message ? true : undefined}
      aria-describedby={errors?.message ? errorId : undefined}
    >
      <legend className="mb-2 font-medium">{`ภาพ ${min} ถึง ${max} ภาพ`}</legend>
      <p role="status" className="sr-only">
        {announcement}
      </p>
      <div ref={list}>
        {value.length > 0 && (
          <ol aria-label="ภาพในบล็อกนี้" className="divide-y border-y">
            {value.map(({ imageId, alt }, position) => {
              const name = imageName(library, imageId)
              const problem = errors?.[position]
              return (
                <li key={imageId} className="space-y-2 py-3">
                  <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
                    <StorefrontImage imageId={imageId} name="" size="size-16" />
                    <span className="min-w-0 flex-1">{name}</span>
                    <div className="flex flex-wrap gap-2">
                      <MoveButtons
                        id={imageId}
                        name={name}
                        index={position}
                        count={value.length}
                        move={move}
                      />
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`นำออก – ${name}`}
                        onClick={() => onChange(value.filter((other) => other.imageId !== imageId))}
                      >
                        <Trash2 />
                        นำออก
                      </Button>
                    </div>
                  </div>
                  <Field
                    label={altLabel}
                    error={problem?.alt?.message ?? problem?.imageId?.message}
                  >
                    {(control) => (
                      <Input
                        {...control}
                        autoComplete="off"
                        value={alt}
                        onChange={(event) =>
                          onChange(
                            value.map((image) =>
                              image.imageId === imageId
                                ? { imageId, alt: event.target.value }
                                : image,
                            ),
                          )
                        }
                      />
                    )}
                  </Field>
                </li>
              )
            })}
          </ol>
        )}
      </div>
      {value.length < max ? (
        <ImagePicker
          action="เพิ่มภาพ"
          context="บล็อกภาพ"
          used={ids}
          onPick={(imageId) => onChange([...value, { imageId, alt: '' }])}
        />
      ) : (
        <p className="text-sm text-muted-foreground">ครบ {max} ภาพแล้ว นำออกก่อนจึงจะเพิ่มได้</p>
      )}
      {errors?.message && <FieldError id={errorId}>{errors.message}</FieldError>}
    </fieldset>
  )
}

function Products({ form, index }: FieldsProps) {
  const products = useQuery(productsQuery)
  return (
    <Controller
      control={form.control}
      name={`blocks.${index}.productIds`}
      render={({ field, fieldState }) => (
        <ReferenceList
          noun="สินค้า"
          value={field.value}
          max={listLimits.productIds.max}
          error={messageOf(fieldState.error)}
          choices={products}
          nameOf={({ title, category }) => `${title} (${categoryName(category)})`}
          none="เพิ่มได้เฉพาะสินค้าที่มีผลอนุมัติที่ยังใช้ได้"
          onChange={field.onChange}
        />
      )}
    />
  )
}

function Channels({ form, index }: FieldsProps) {
  const channels = useQuery(channelsQuery)
  return (
    <Controller
      control={form.control}
      name={`blocks.${index}.channelIds`}
      render={({ field, fieldState }) => (
        <ReferenceList
          noun="ช่องทาง"
          value={field.value}
          max={listLimits.channelIds.max}
          error={messageOf(fieldState.error)}
          choices={channels}
          nameOf={({ type, address }) => `${channelTypeName(type)} ${address}`}
          none="เพิ่มได้เฉพาะช่องทางที่ผ่านการตรวจแล้ว"
          onChange={field.onChange}
        />
      )}
    />
  )
}

/** The server names one item of the list, and the list shows what is wrong once. */
const messageOf = (error?: { message?: string } | { message?: string }[]) =>
  Array.isArray(error) ? error.find((item) => item)?.message : error?.message
