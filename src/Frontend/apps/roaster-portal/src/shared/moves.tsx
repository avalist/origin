import { Button } from '@origin/ui'
import { ArrowDown, ArrowUp } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'

type Step = 1 | -1

/**
 * Moves the items of a list by button. Put `MoveButtons` in each item, and `announcement` in an element with the role
 * `status` that is always on the page.
 */
export function useMoves(
  ids: readonly string[],
  /** What an item is called, such as "ภาพ". */
  noun: string,
  onMove: (from: number, to: number) => void,
) {
  const list = useRef<HTMLDivElement>(null)
  const moved = useRef<{ id: string; to: number; step: Step }>(undefined)
  const [announcement, setAnnouncement] = useState('')

  // An item that moves loses focus. At the end of the list only the other direction is left.
  useEffect(() => {
    if (!moved.current) return
    const { id, to, step } = moved.current
    // The page can render once more before the new order arrives.
    if (ids[to] !== id) return
    moved.current = undefined
    const button = (direction: number) =>
      list.current?.querySelector<HTMLButtonElement>(
        `[data-move="${id}"][data-step="${direction}"]:not(:disabled)`,
      )
    ;(button(step) ?? button(-step))?.focus()
  }, [ids])

  return {
    /** Around the list. */
    list,
    announcement,
    move: (index: number, step: Step) => {
      const id = ids[index]
      if (id === undefined) return
      moved.current = { id, to: index + step, step }
      onMove(index, index + step)
      setAnnouncement(`ย้ายไปเป็น${noun}ที่ ${index + step + 1} จาก ${ids.length}`)
    },
  }
}

/** The items in their new order. */
export function moveItem<Item>(items: readonly Item[], from: number, to: number) {
  const next = [...items]
  next.splice(to, 0, ...next.splice(from, 1))
  return next
}

export function MoveButtons({
  id,
  name,
  index,
  count,
  move,
}: {
  id: string
  name: string
  index: number
  count: number
  move: (index: number, step: Step) => void
}) {
  return (
    <>
      <Button
        variant="quiet"
        size="small"
        data-move={id}
        data-step={-1}
        aria-label={`เลื่อนขึ้น – ${name}`}
        disabled={index === 0}
        onClick={() => move(index, -1)}
      >
        <ArrowUp />
        เลื่อนขึ้น
      </Button>
      <Button
        variant="quiet"
        size="small"
        data-move={id}
        data-step={1}
        aria-label={`เลื่อนลง – ${name}`}
        disabled={index === count - 1}
        onClick={() => move(index, 1)}
      >
        <ArrowDown />
        เลื่อนลง
      </Button>
    </>
  )
}
