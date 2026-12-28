import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { fakeApi } from './fake-api'
import { failedWork, page } from './test-data'

const replay = 'POST /api/v1/admin/failed-work/notification/work-1/replay'
const reason = 'แก้การตั้งค่าอีเมลแล้ว'

beforeEach(() => window.history.replaceState(null, '', '/failed-work'))

function open() {
  const api = fakeApi('active')
  const server = { items: [failedWork()] }
  api.answer('GET /api/v1/admin/failed-work', () => page(server.items))
  render(<App />)
  return { api, server, user: userEvent.setup() }
}
const openForm = async (user: ReturnType<typeof userEvent.setup>) =>
  user.click(await screen.findByRole('button', { name: /^ส่งทำใหม่ – ส่งอีเมล/ }))
const send = () => screen.getByRole('button', { name: 'ส่งทำใหม่' })

test('sends failed work again with a reason', async () => {
  const { api, server, user } = open()
  api.answer(replay, () => {
    server.items = []
    return new Response(null, { status: 204 })
  })
  await openForm(user)
  expect(screen.getByLabelText(/^เหตุผล/)).toHaveFocus()
  await user.type(screen.getByLabelText(/^เหตุผล/), 'สั้นไป')
  await user.click(send())
  expect(await screen.findByText('ใช้อย่างน้อย 10 ตัวอักษร')).toBeVisible()
  expect(api.calls(replay)).toEqual([])

  await user.clear(screen.getByLabelText(/^เหตุผล/))
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  await user.click(send())

  expect(await screen.findByText('ส่งงาน “ส่งอีเมล” กลับเข้าคิวแล้ว')).toBeVisible()
  expect(await screen.findByText('ไม่มีงานที่ต้องจัดการ')).toBeVisible()
  expect(screen.queryByRole('form')).not.toBeInTheDocument()
  expect(screen.getByRole('heading', { level: 1 })).toHaveFocus()
  expect(api.calls(replay).map((call) => call.body)).toEqual([{ reason }])
})

test('work that someone else already sent is explained, and leaves the list', async () => {
  const { api, server, user } = open()
  api.refuse(replay, 409, 'item_not_replayable')
  await openForm(user)
  await user.type(screen.getByLabelText(/^เหตุผล/), reason)
  server.items = []
  await user.click(send())

  expect(await screen.findByRole('alert')).toHaveTextContent('ส่งงานนี้ทำใหม่ไม่ได้แล้ว')
  await waitFor(() => expect(screen.queryByRole('table')).not.toBeInTheDocument())
  expect(screen.getByLabelText(/^เหตุผล/)).toHaveValue(reason)
})
