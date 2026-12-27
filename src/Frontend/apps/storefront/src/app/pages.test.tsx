import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, test, vi } from 'vitest'
import ErrorPage from './error'
import NotFoundPage from './not-found'

test('the error page gives a reference, hides the message and retries', async () => {
  const user = userEvent.setup()
  const retry = vi.fn()
  render(
    <ErrorPage error={Object.assign(new Error('secret'), { digest: '12345' })} retry={retry} />,
  )

  expect(screen.getByRole('alert')).toHaveTextContent('รหัสอ้างอิง 12345')
  expect(screen.queryByText(/secret/)).not.toBeInTheDocument()
  await user.tab()
  await user.keyboard('{Enter}')
  expect(retry).toHaveBeenCalledOnce()
})

test('the not-found page links home', () => {
  render(<NotFoundPage />)
  expect(screen.getByRole('heading', { name: 'ไม่พบหน้านี้' })).toBeVisible()
  expect(screen.getByRole('link', { name: 'กลับหน้าแรก' })).toHaveAttribute('href', '/')
})
