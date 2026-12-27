import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, test, vi } from 'vitest'
import { Alert, Button, ErrorBoundary, Field, Input, Spinner } from '../src'

test('a button does not submit a form unless asked to', () => {
  render(<Button>บันทึก</Button>)
  expect(screen.getByRole('button')).toHaveAttribute('type', 'button')
})

test('a loading button keeps focus and ignores presses', async () => {
  const user = userEvent.setup()
  const onClick = vi.fn()
  const onSubmit = vi.fn()
  const form = (loading: boolean) => (
    <form onSubmit={onSubmit}>
      <Button type="submit" loading={loading} onClick={onClick}>
        บันทึก
      </Button>
    </form>
  )
  const { rerender } = render(form(false))
  await user.tab()
  rerender(form(true))

  const button = screen.getByRole('button')
  expect(button).toHaveFocus()
  expect(button).toHaveAttribute('aria-busy', 'true')
  await user.keyboard('{Enter}')
  expect(onClick).not.toHaveBeenCalled()
  expect(onSubmit).not.toHaveBeenCalled()
})

test('a field links its label and error to the control', () => {
  const field = (error?: string) => (
    <Field label="ชื่อร้าน" error={error}>
      {(control) => <Input {...control} />}
    </Field>
  )
  const { rerender } = render(field())
  const input = screen.getByRole('textbox', { name: 'ชื่อร้าน' })
  expect(input).toBeValid()
  expect(input).not.toHaveAttribute('aria-describedby')

  rerender(field('กรุณากรอกชื่อร้าน'))
  expect(input).toBeInvalid()
  expect(input).toHaveAccessibleDescription('กรุณากรอกชื่อร้าน')
})

test('states are announced by role', () => {
  render(
    <>
      <Alert>มีปัญหา</Alert>
      <Spinner>กำลังโหลด</Spinner>
    </>,
  )
  expect(screen.getByRole('alert')).toHaveTextContent('มีปัญหา')
  expect(screen.getByRole('status')).toHaveTextContent('กำลังโหลด')
})

test('a render failure shows the fallback', () => {
  vi.spyOn(console, 'error').mockImplementation(() => {})
  function Broken(): never {
    throw new Error('broken')
  }
  render(
    <ErrorBoundary fallback={<p>หน้านี้มีปัญหา</p>}>
      <Broken />
    </ErrorBoundary>,
  )
  expect(screen.getByText('หน้านี้มีปัญหา')).toBeVisible()
  vi.restoreAllMocks()
})
