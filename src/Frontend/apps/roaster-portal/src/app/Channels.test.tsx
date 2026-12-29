import type { components } from '@origin/api-client'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, expect, test } from 'vitest'
import { App } from './App'
import { access, fakeApi } from './fake-api'

type Channel = components['schemas']['ChannelResponse']

const base = '/api/v1/brand/channels'
const one = `${base}/channel-1`
const address = 'https://www.instagram.com/doi'
const row = `Instagram ${address}`

const channel = (values: Partial<Channel> = {}): Channel => ({
  id: 'channel-1',
  type: 'instagram',
  address,
  verification: null,
  check: null,
  ...values,
})
const check = (status: string, values: Partial<NonNullable<Channel['check']>> = {}) => ({
  status,
  code: 'CC-ABCD2345',
  submittedAt: null,
  decidedAt: null,
  refusalReason: null,
  ...values,
})

beforeEach(() => window.history.replaceState(null, '', '/channels'))

function open(...channels: Channel[]) {
  const api = fakeApi('active')
  const server = { channels }
  api.answer('GET /api/v1/brand/access', () => access('owner'))
  api.answer(`GET ${base}`, () => server.channels)
  render(<App />)
  return { api, server, user: userEvent.setup() }
}

const button = (name: string) => screen.findByRole('button', { name })
const noContent = () => new Response(null, { status: 204 })

test('adds a channel, and explains an address that the server refuses', async () => {
  const { api, server, user } = open()
  expect(await screen.findByText(/ยังไม่มีช่องทาง/)).toBeVisible()
  await user.click(await button('เพิ่มช่องทาง'))
  expect(screen.getByLabelText('ประเภท')).toHaveFocus()
  await user.selectOptions(screen.getByLabelText('ประเภท'), 'instagram')
  const input = screen.getByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์')
  api.refuse(`POST ${base}`, 400, 'validation_failed', { address: [{ code: 'address_invalid' }] })
  await user.type(input, 'https://ig.example.com/doi{Enter}')
  expect(await screen.findByText(/ใช้ที่อยู่เต็มของ instagram.com/)).toBeVisible()

  api.respond(`POST ${base}`, () => {
    server.channels = [channel()]
    return Response.json({ id: 'channel-1' })
  })
  await user.clear(input)
  await user.type(input, `${address}{Enter}`)

  expect(await screen.findByText('เพิ่ม Instagram แล้ว ขั้นตอนต่อไปคือขอรหัส')).toBeVisible()
  expect(await screen.findByRole('row', { name: /ยังไม่ได้ตรวจ/ })).toHaveTextContent(address)
  expect(api.bodies(`POST ${base}`)[1]).toEqual({ type: 'instagram', address })
})

test('gets a code, shows what to do with it and asks for the check', async () => {
  const { api, server, user } = open(channel())
  api.refuse(`POST ${one}/checks`, 403, 'activity_unavailable')
  await user.click(await button(`ขอรหัส – ${row}`))
  expect(await screen.findByRole('alert')).toHaveTextContent('ข้อมูลเดิมยังอยู่')

  api.respond(`POST ${one}/checks`, () => {
    server.channels = [channel({ check: check('open') })]
    return Response.json({ code: 'CC-ABCD2345' })
  })
  await user.click(await button(`ขอรหัส – ${row}`))
  expect(await screen.findByText('CC-ABCD2345')).toBeVisible()
  expect(screen.getByRole('heading', { name: 'รหัสของ Instagram' })).toHaveFocus()

  api.respond(`POST ${one}/checks/submit`, () => {
    server.channels = [channel({ check: check('waiting') })]
    return noContent()
  })
  await user.click(await button('วางรหัสแล้ว ขอให้ตรวจ'))

  expect(await screen.findByText('ขอให้ตรวจ Instagram แล้ว')).toBeVisible()
  expect(await screen.findByText('รอผู้ดูแลระบบตรวจ')).toBeVisible()
})

test('shows why a check was refused beside a verification that still holds', async () => {
  open(
    channel({
      verification: {
        status: 'verified',
        verifiedAt: '2026-03-01T03:00:00Z',
        validUntil: '2027-03-01T03:00:00Z',
        withdrawnAt: null,
        withdrawalReason: null,
      },
      check: check('refused', { code: null, refusalReason: 'ไม่พบรหัสในหน้านี้' }),
    }),
  )

  const table = await screen.findByRole('table', { name: 'ช่องทางของแบรนด์' })
  expect(within(table).getByText('ตรวจแล้ว')).toBeVisible()
  expect(within(table).getByText('ไม่ผ่านการตรวจ')).toBeVisible()
  expect(within(table).getByText(/ไม่พบรหัสในหน้านี้/)).toBeVisible()
  expect(within(table).getByRole('button', { name: `ขอรหัส – ${row}` })).toBeVisible()
})

test('shows both reasons when a check was refused and the verification withdrawn', async () => {
  open(
    channel({
      verification: {
        status: 'withdrawn',
        verifiedAt: '2026-03-01T03:00:00Z',
        validUntil: '2027-03-01T03:00:00Z',
        withdrawnAt: '2026-12-01T03:00:00Z',
        withdrawalReason: 'หน้าร้านเปลี่ยนเจ้าของแล้ว',
      },
      check: check('refused', { code: null, refusalReason: 'ไม่พบรหัสในหน้านี้' }),
    }),
  )

  expect(await screen.findByText('เหตุผลที่ยกเลิก: หน้าร้านเปลี่ยนเจ้าของแล้ว')).toBeVisible()
  expect(screen.getByText('เหตุผลที่ไม่ผ่าน: ไม่พบรหัสในหน้านี้')).toBeVisible()
})

test('warns that another address needs a new check, and removes only after a question', async () => {
  const { api, server, user } = open(channel({ check: check('waiting') }))
  await user.click(await button(`เปลี่ยน – ${row}`))
  expect(screen.getByText(/ผลตรวจและรหัสเดิมจะใช้ไม่ได้/)).toBeVisible()
  api.succeed(`PUT ${one}`)
  await user.type(screen.getByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์'), '2{Enter}')
  expect(await screen.findByText('บันทึกที่อยู่ของ Instagram แล้ว')).toBeVisible()
  expect(api.bodies(`PUT ${one}`)).toEqual([{ address: `${address}2` }])

  api.respond(`DELETE ${one}`, () => {
    server.channels = []
    return noContent()
  })
  await user.click(await button(`นำออก – ${row}`))
  expect(api.calls(`DELETE ${one}`)).toHaveLength(0)
  await user.click(await button('ยืนยันนำออก'))

  expect(await screen.findByText('นำ Instagram ออกแล้ว')).toBeVisible()
  expect(await screen.findByText(/ยังไม่มีช่องทาง/)).toBeVisible()
  await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveFocus())
})

test('says that a channel is gone when it was removed elsewhere, and lets the owner leave', async () => {
  const { api, server, user } = open(channel())
  await user.click(await button(`เปลี่ยน – ${row}`))
  api.refuse(`PUT ${one}`, 404, 'channel_unknown')
  server.channels = []
  await user.type(screen.getByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์'), '2{Enter}')

  expect(await screen.findByRole('alert')).toHaveTextContent('ไม่พบช่องทางนี้')
  expect(await screen.findByText(/ยังไม่มีช่องทาง/)).toBeVisible()
  expect(screen.queryByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์')).not.toBeInTheDocument()
  await user.click(screen.getByRole('link', { name: 'หน้าแรก' }))
  await waitFor(() => expect(window.location.pathname).toBe('/'))
})
