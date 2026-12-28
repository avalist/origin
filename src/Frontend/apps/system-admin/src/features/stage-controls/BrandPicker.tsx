import { ErrorAlert } from '@origin/account'
import { Button, Input, Spinner } from '@origin/ui'
import { useEffect, useId, useRef, useState } from 'react'
import { z } from 'zod'
import { useBrandOptions } from './queries'

const shownAtOnce = 8

/** Finds a brand by its name. An id also works, because the brand may not be loaded yet. */
export function BrandPicker({
  onPick,
  onCancel,
}: {
  onPick: (brandId: string) => void
  onCancel: () => void
}) {
  const brands = useBrandOptions()
  const [text, setText] = useState('')
  const input = useRef<HTMLInputElement>(null)
  const inputId = useId()
  useEffect(() => input.current?.focus(), [])

  const wanted = text.trim().toLowerCase()
  const loaded = brands.data?.pages.flatMap((page) => page.items)
  const found = loaded?.filter(
    ({ id, name }) => name.toLowerCase().includes(wanted) || id === wanted,
  )
  const isUnlistedId = found?.length === 0 && z.guid().safeParse(wanted).success

  return (
    <div className="space-y-3 border-t px-4 py-4">
      <div className="max-w-md space-y-2">
        <label htmlFor={inputId} className="block font-medium">
          ค้นหาแบรนด์ด้วยชื่อหรือรหัส
        </label>
        <Input
          ref={input}
          id={inputId}
          type="search"
          autoComplete="off"
          value={text}
          onChange={(event) => setText(event.target.value)}
          className="w-full"
        />
      </div>
      {brands.isPending && <Spinner>กำลังโหลดแบรนด์</Spinner>}
      <ErrorAlert error={brands.error} hint="ยังกรอกรหัสแบรนด์ให้ครบเพื่อเลือกได้" />
      {brands.isError && (
        <Button
          variant="quiet"
          size="small"
          loading={brands.isFetching}
          onClick={() => void brands.refetch()}
        >
          โหลดแบรนด์อีกครั้ง
        </Button>
      )}
      {found && found.length > 0 && (
        <ul aria-label="แบรนด์ที่พบ" className="flex flex-wrap gap-2">
          {found.slice(0, shownAtOnce).map(({ id, name }) => (
            <li key={id} className="min-w-0">
              <Button
                variant="quiet"
                size="small"
                className="max-w-full whitespace-normal wrap-anywhere"
                onClick={() => onPick(id)}
              >
                {name}
              </Button>
            </li>
          ))}
        </ul>
      )}
      {(isUnlistedId || (brands.isError && z.guid().safeParse(wanted).success)) && (
        <Button variant="quiet" size="small" onClick={() => onPick(wanted)}>
          ใช้รหัสแบรนด์นี้
        </Button>
      )}
      <p role="status" className="text-sm text-muted-foreground">
        {found &&
          [
            found.length === 0 && !isUnlistedId && 'ไม่พบแบรนด์ที่ตรงกัน',
            found.length > shownAtOnce &&
              `แสดง ${shownAtOnce} จาก ${found.length} แบรนด์ พิมพ์ชื่อเพิ่มเพื่อให้แคบลง`,
            brands.hasNextPage && 'ยังมีแบรนด์ที่ไม่ได้โหลด',
          ]
            .filter(Boolean)
            .join(' · ')}
      </p>
      <div className="flex flex-wrap gap-2">
        {brands.hasNextPage && (
          <Button
            variant="quiet"
            size="small"
            loading={brands.isFetchingNextPage}
            onClick={() => void brands.fetchNextPage()}
          >
            โหลดแบรนด์เพิ่ม
          </Button>
        )}
        <Button variant="quiet" size="small" onClick={onCancel}>
          ปิดการค้นหา
        </Button>
      </div>
    </div>
  )
}
