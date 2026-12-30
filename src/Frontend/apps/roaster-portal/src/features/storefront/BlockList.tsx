import { Button, ConfirmDialog, FieldError, Status } from '@origin/ui'
import { useQuery } from '@tanstack/react-query'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { useFieldArray, useWatch, type UseFormReturn } from 'react-hook-form'
import { MoveButtons, useMoves } from '../../shared/moves'
import { BlockFields } from './BlockFields'
import {
  isEmptyBlock,
  maxBlocks,
  newBlock,
  typesThatFit,
  type BlockType,
  type BlockValues,
  type StorefrontValues,
} from './content-values'
import { blockNames } from './labels'
import { channelsQuery, productsQuery } from './queries'

const typeName = (type: string) => blockNames[type] ?? type

/** The blocks in the order of the page. One of them is open for editing at a time. */
export function BlockList({
  form,
  openId,
  onOpen,
  focusSection,
}: {
  form: UseFormReturn<StorefrontValues>
  openId?: string
  onOpen: (blockId?: string) => void
  focusSection: () => void
}) {
  const rows = useFieldArray({ control: form.control, name: 'blocks', keyName: 'key' })
  const blocks = useWatch({ control: form.control, name: 'blocks' })
  const products = useQuery(productsQuery).data
  const channels = useQuery(channelsQuery).data
  const { list, announcement, move } = useMoves(
    blocks.map(({ id }) => id),
    'บล็อก',
    rows.move,
  )
  const [removing, setRemoving] = useState<{ index: number; name: string }>()
  const { errors } = form.formState
  const choices = typesThatFit(blocks)

  // Only after the person opened it, and not when it opens because something in it is wrong.
  const opened = useRef<string>(undefined)
  useEffect(() => {
    if (!openId || opened.current !== openId) return
    const field = list.current?.querySelector<HTMLElement>(`#block-${openId} :is(input, textarea)`)
    // A block that was just added appears one step later.
    if (!field) return
    opened.current = undefined
    field.focus()
  }, [openId, blocks, list])
  const open = (blockId: string) => {
    opened.current = blockId
    onOpen(blockId)
  }

  const add = (type: BlockType) => {
    const block = newBlock(type)
    rows.append(block, { shouldFocus: false })
    open(block.id)
  }

  return (
    <>
      <p role="status" className="sr-only">
        {announcement}
      </p>
      {blocks.length === 0 && (
        <p className="text-muted-foreground">
          ยังไม่มีบล็อก เพิ่มบล็อกแรกด้านล่าง ผู้บริโภคจะเห็นตามลำดับในรายการนี้เมื่อเผยแพร่แล้ว
        </p>
      )}
      <div ref={list}>
        {blocks.length > 0 && (
          <ol aria-label="บล็อกในหน้าร้าน" className="divide-y border-y">
            {blocks.map((block, index) => {
              const isOpen = block.id === openId
              const name = `บล็อกที่ ${index + 1} ${typeName(block.type)}`
              const hasUnavailable =
                hasOther(block.productIds, products) || hasOther(block.channelIds, channels)
              return (
                <li key={block.id} className="py-3">
                  <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
                    <span className="w-6 text-right text-muted-foreground tabular-nums">
                      {index + 1}
                    </span>
                    <div className="min-w-0 flex-1 basis-48">
                      <p className="flex flex-wrap items-center gap-x-2 gap-y-1 font-medium">
                        {typeName(block.type)}
                        {errors.blocks?.[index] && <Status tone="stop">ต้องแก้ไข</Status>}
                        {hasUnavailable && <Status tone="stop">มีรายการที่ใช้ไม่ได้แล้ว</Status>}
                      </p>
                      <p className="truncate text-sm text-muted-foreground">{summary(block)}</p>
                    </div>
                    <div className="flex flex-wrap gap-2">
                      <MoveButtons
                        id={block.id}
                        name={name}
                        index={index}
                        count={blocks.length}
                        move={move}
                      />
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`${isOpen ? 'ปิด' : 'แก้ไข'} – ${name}`}
                        aria-expanded={isOpen}
                        aria-controls={isOpen ? `block-${block.id}` : undefined}
                        onClick={() => (isOpen ? onOpen() : open(block.id))}
                      >
                        <Pencil />
                        {isOpen ? 'ปิด' : 'แก้ไข'}
                      </Button>
                      <Button
                        variant="quiet"
                        size="small"
                        aria-label={`นำออก – ${name}`}
                        onClick={() => {
                          if (!isEmptyBlock(block)) setRemoving({ index, name })
                          else {
                            rows.remove(index)
                            focusSection()
                          }
                        }}
                      >
                        <Trash2 />
                        นำออก
                      </Button>
                    </div>
                  </div>
                  {isOpen && (
                    <div
                      id={`block-${block.id}`}
                      role="group"
                      aria-label={`แก้ไข${name}`}
                      className="mt-3 max-w-2xl space-y-4 sm:ml-9"
                    >
                      <BlockFields key={index} form={form} index={index} type={block.type} />
                    </div>
                  )}
                </li>
              )
            })}
          </ol>
        )}
      </div>
      {errors.blocks?.message && <FieldError id="blocks-error">{errors.blocks.message}</FieldError>}
      {choices.length > 0 ? (
        <div role="group" aria-labelledby="add-block" className="space-y-2">
          <p id="add-block" className="font-medium">
            เพิ่มบล็อก
          </p>
          <div className="flex flex-wrap gap-2">
            {choices.map((type) => (
              <Button key={type} variant="quiet" size="small" onClick={() => add(type)}>
                <Plus />
                {typeName(type)}
              </Button>
            ))}
          </div>
        </div>
      ) : (
        <p className="text-muted-foreground">ครบ {maxBlocks} บล็อกแล้ว นำบล็อกออกก่อนจึงจะเพิ่มได้</p>
      )}
      <ConfirmDialog
        open={!!removing}
        title={`นำ${removing?.name ?? 'บล็อก'}ออกใช่ไหม`}
        action="นำบล็อกออก"
        cancel="เก็บบล็อกไว้"
        onCancel={() => setRemoving(undefined)}
        onConfirm={() => {
          if (removing) rows.remove(removing.index)
          setRemoving(undefined)
        }}
        onClosed={focusSection}
      >
        <p>เนื้อหาในบล็อกนี้จะหายจากฉบับร่างเมื่อกดบันทึก ภาพยังอยู่ในคลัง</p>
      </ConfirmDialog>
    </>
  )
}

/** False until the choices are known. */
const hasOther = (ids: readonly string[], choices?: readonly { id: string }[]) =>
  !!choices && ids.some((id) => !choices.some((choice) => choice.id === id))

function summary(block: BlockValues) {
  const count =
    block.images.length > 0
      ? `${block.images.length} ภาพ`
      : block.productIds.length + block.channelIds.length > 0
        ? `${block.productIds.length + block.channelIds.length} รายการ`
        : ''
  return (
    [block.heading.trim() || block.text.trim(), count].filter(Boolean).join(' · ') || 'ยังไม่มีเนื้อหา'
  )
}
