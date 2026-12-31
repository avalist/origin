import type { components } from '@origin/api-client'
import { render, screen, waitFor } from '@testing-library/react'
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
  status: 'live',
  reviewCause: null,
  reviewReason: null,
  decisionReason: null,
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
    return Response.json({ id: 'channel-1', status: 'live' })
  })
  await user.clear(input)
  await user.type(input, `${address}{Enter}`)

  expect(await screen.findByText('เพิ่ม Instagram แล้ว ใช้งานได้ทันที')).toBeVisible()
  expect(await screen.findByRole('row', { name: /ใช้งานได้/ })).toHaveTextContent(address)
  expect(api.bodies(`POST ${base}`)[1]).toEqual({ type: 'instagram', address })
})

test('says that an added channel must pass a review first, and why', async () => {
  const { api, server, user } = open()
  await user.click(await button('เพิ่มช่องทาง'))
  await user.selectOptions(screen.getByLabelText('ประเภท'), 'instagram')
  api.respond(`POST ${base}`, () => {
    server.channels = [channel({ status: 'review', reviewCause: 'duplicate_address' })]
    return Response.json({ id: 'channel-1', status: 'review' })
  })
  await user.type(screen.getByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์'), `${address}{Enter}`)

  expect(await screen.findByText(/^เพิ่ม Instagram แล้ว ช่องทางนี้ต้องผ่านการตรวจสอบก่อน/)).toBeVisible()
  const shown = await screen.findByRole('row', { name: /รอการตรวจสอบ/ })
  expect(shown).toHaveTextContent('มีแบรนด์อื่นใช้ที่อยู่นี้ด้วย')
  expect(shown).toHaveTextContent('ช่องทางนี้ถูกซ่อนจนกว่าจะผ่าน')
})

test('shows both reasons of the operator while a channel is hidden, and none once it passed', async () => {
  const reasons = {
    reviewCause: 'operator',
    reviewReason: 'หน้าร้านเปลี่ยนเจ้าของแล้ว',
  }
  open(
    channel({ ...reasons, status: 'refused', decisionReason: 'หน้านี้เป็นของร้านอื่น' }),
    channel({ ...reasons, id: 'channel-2', type: 'line', address: 'https://line.me/doi' }),
  )

  const refused = await screen.findByRole('row', { name: /ไม่ผ่านการตรวจสอบ/ })
  expect(refused).toHaveTextContent('เหตุผลจากผู้ดูแลระบบ: หน้าร้านเปลี่ยนเจ้าของแล้ว')
  expect(refused).toHaveTextContent('เหตุผลที่ไม่ผ่าน: หน้านี้เป็นของร้านอื่น')
  expect(screen.getByRole('row', { name: /LINE/ })).not.toHaveTextContent('เหตุผล')
})

test('warns that a hidden channel stays in review, and removes only after a question', async () => {
  const { api, server, user } = open(channel({ status: 'review', reviewCause: 'open_review' }))
  await user.click(await button(`เปลี่ยน – ${row}`))
  expect(screen.getByText(/ที่อยู่ใหม่ต้องผ่านการตรวจสอบก่อน/)).toBeVisible()
  const input = screen.getByLabelText('ที่อยู่หน้าร้านหรือโปรไฟล์')
  api.refuse(`PUT ${one}`, 403, 'activity_unavailable')
  await user.type(input, '2{Enter}')
  expect(await screen.findByRole('alert')).toHaveTextContent('ข้อมูลเดิมยังอยู่')
  api.succeed(`PUT ${one}`)
  await user.type(input, '{Enter}')
  expect(await screen.findByText('บันทึกที่อยู่ของ Instagram แล้ว')).toBeVisible()
  expect(api.bodies(`PUT ${one}`).at(-1)).toEqual({ address: `${address}2` })

  api.respond(`DELETE ${one}`, () => {
    server.channels = []
    return noContent()
  })
  await user.click(await button(`นำออก – ${row}`))
  expect(screen.getByText(/หากเพิ่มที่อยู่เดิมใหม่/)).toBeVisible()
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
