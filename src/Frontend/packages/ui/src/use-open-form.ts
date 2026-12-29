import { useRef, useState } from 'react'
import { useLeaveGuard } from './use-leave-guard'

/**
 * Needs a data router, so it has an entry of its own and the storefront never loads it.
 *
 * Keeps one form open at a time on a page, and asks before anything typed in it is lost. Spread `discard` onto a
 * ConfirmDialog. `focusOn` returns focus to what a form was about, once that form is gone.
 */
export function useOpenForm<Form>(focusOn: (form: Form) => void) {
  const [editing, setEditing] = useState<Form>()
  const [isUnsaved, setIsUnsaved] = useState(false)
  /** What to do once the person agrees to lose what was typed. */
  const [asked, setAsked] = useState<{ then: () => void }>()
  const last = useRef<Form>(undefined)
  /** Kept outside the state, because a dialog that closes still holds the values from before. */
  const isOpen = useRef(false)
  const blocker = useLeaveGuard(isUnsaved)
  const isLeaving = blocker.state === 'blocked'

  const show = (next?: Form) => {
    last.current = next ?? editing ?? last.current
    isOpen.current = !!next
    // A new form takes focus itself.
    if (!next && editing) focusOn(editing)
    setIsUnsaved(false)
    setEditing(next)
  }
  const ask = (then: () => void) => (isUnsaved ? setAsked({ then }) : then())

  return {
    editing,
    isUnsaved,
    setIsUnsaved,
    /** Opens a form in place of the current one, or only closes that one. */
    open: (next?: Form) => ask(() => show(next)),
    /** Closes the form without a question, because it was saved. */
    close: () => show(),
    /** Closes the form for something else on the page. */
    leave: (then: () => void) =>
      ask(() => {
        isOpen.current = false
        setIsUnsaved(false)
        setEditing(undefined)
        then()
      }),
    discard: {
      open: !!asked || isLeaving,
      title: 'ทิ้งสิ่งที่ยังไม่ได้บันทึกใช่ไหม',
      action: 'ทิ้งการแก้ไข',
      cancel: 'กลับไปแก้ไขต่อ',
      onCancel: () => {
        setAsked(undefined)
        if (isLeaving) blocker.reset()
      },
      onConfirm: () => {
        setAsked(undefined)
        if (isLeaving) blocker.proceed()
        else asked?.then()
      },
      onClosed: () => {
        // A form that was opened instead has taken focus itself.
        if (last.current && !isOpen.current) focusOn(last.current)
      },
    },
  }
}
