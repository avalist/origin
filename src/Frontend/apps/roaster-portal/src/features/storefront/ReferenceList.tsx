import { LoadState } from '@origin/account'
import { Button, FieldError, Select, Status } from '@origin/ui'
import type { UseQueryResult } from '@tanstack/react-query'
import { Plus, Trash2 } from 'lucide-react'
import { useId, useRef, useState } from 'react'
import { MoveButtons, moveItem, useMoves } from '../../shared/moves'
import { storefrontErrors } from './labels'

/** Products or channels in a block, in the order of the page. Only those that qualify now can be added. */
export function ReferenceList<Item extends { id: string }>({
  noun,
  value,
  max,
  error,
  choices,
  nameOf,
  none,
  onChange,
}: {
  /** What an item is called, such as "สินค้า". */
  noun: string
  value: readonly string[]
  max: number
  error?: string
  /** Everything that qualifies now. */
  choices: UseQueryResult<Item[]>
  nameOf: (item: Item) => string
  /** What to do when nothing qualifies. */
  none: string
  onChange: (ids: string[]) => void
}) {
  const errorId = useId()
  const selectId = useId()
  const select = useRef<HTMLSelectElement>(null)
  const [picked, setPicked] = useState('')
  const { list, announcement, move } = useMoves(value, noun, (from, to) =>
    onChange(moveItem(value, from, to)),
  )
  const { data } = choices
  const left = data?.filter(({ id }) => !value.includes(id))
  // It can be added elsewhere, or stop qualifying, while it is picked here.
  const next = left?.find(({ id }) => id === picked)
  const focusSelect = () => select.current?.focus()

  return (
    <fieldset
      className="min-w-0 space-y-3"
      data-invalid={error ? true : undefined}
      aria-describedby={error ? errorId : undefined}
    >
      <legend className="mb-2 font-medium">{`${noun} ไม่เกิน ${max} รายการ`}</legend>
      <p role="status" className="sr-only">
        {announcement}
      </p>
      <div ref={list}>
        {value.length > 0 && (
          <ol aria-label={`${noun}ในบล็อกนี้`} className="divide-y border-y">
            {value.map((id, index) => {
              const item = data?.find((choice) => choice.id === id)
              const name = item ? nameOf(item) : `${noun}ที่ ${index + 1}`
              return (
                <li key={id} className="flex flex-wrap items-center gap-x-3 gap-y-2 py-2">
                  <div className="min-w-0 flex-1 basis-48 wrap-anywhere">
                    {name} {data && !item && <Status tone="stop">ใช้ไม่ได้แล้ว</Status>}
                  </div>
                  <div className="flex flex-wrap gap-2">
                    <MoveButtons
                      id={id}
                      name={name}
                      index={index}
                      count={value.length}
                      move={move}
                    />
                    <Button
                      variant="quiet"
                      size="small"
                      aria-label={`นำออก – ${name}`}
                      onClick={() => {
                        onChange(value.filter((other) => other !== id))
                        focusSelect()
                      }}
                    >
                      <Trash2 />
                      นำออก
                    </Button>
                  </div>
                </li>
              )
            })}
          </ol>
        )}
      </div>
      {data && value.some((id) => !data.some((choice) => choice.id === id)) && (
        <p className="text-sm text-muted-foreground">
          รายการที่ใช้ไม่ได้แล้วยังเก็บไว้ในฉบับร่างได้ แต่หน้าร้านจะไม่แสดง และต้องนำออกหรือได้รับอนุมัติใหม่ก่อนเผยแพร่
        </p>
      )}
      <LoadState query={choices} loading={`กำลังโหลด${noun}`} texts={storefrontErrors} />
      {data && (
        <div className="space-y-2">
          <label htmlFor={selectId} className="block">
            เพิ่ม{noun}
          </label>
          <div className="flex flex-wrap items-center gap-2">
            <Select
              // It stays when nothing is left to add, so that focus has somewhere to go.
              ref={select}
              id={selectId}
              className="w-full sm:w-80"
              value={next ? picked : ''}
              onChange={(event) => setPicked(event.target.value)}
            >
              <option value="">
                {data.length === 0
                  ? `ยังไม่มี${noun}ที่ใช้ได้`
                  : left?.length === 0
                    ? 'เพิ่มครบทุกรายการแล้ว'
                    : 'เลือกรายการ'}
              </option>
              {left?.map((item) => (
                <option key={item.id} value={item.id}>
                  {nameOf(item)}
                </option>
              ))}
            </Select>
            <Button
              variant="quiet"
              disabled={!next || value.length >= max}
              onClick={() => {
                if (!next) return
                onChange([...value, next.id])
                setPicked('')
                focusSelect()
              }}
            >
              <Plus />
              เพิ่ม
            </Button>
          </div>
          {data.length === 0 && <p className="text-sm text-muted-foreground">{none}</p>}
          {value.length >= max && (
            <p className="text-sm text-muted-foreground">ครบ {max} รายการแล้ว นำออกก่อนจึงจะเพิ่มได้</p>
          )}
        </div>
      )}
      {error && <FieldError id={errorId}>{error}</FieldError>}
    </fieldset>
  )
}
