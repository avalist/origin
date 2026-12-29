import { Button, Status, Table } from '@origin/ui'
import { ExternalLink } from 'lucide-react'
import { formatDay, formatTime } from '../../shared/time'
import { channelStates, channelTypeName } from './labels'
import type { Channel } from './queries'

export const channelName = ({ type, address }: Channel) => `${channelTypeName(type)} ${address}`

export type ChannelAction = 'verify' | 'refuse' | 'withdraw_channel'

export const ChannelsTable = ({
  channels,
  onAct,
}: {
  channels: Channel[]
  onAct: (action: ChannelAction, channel: Channel) => void
}) =>
  channels.length === 0 ? (
    <p className="px-4 pb-4">แบรนด์ยังไม่มีช่องทาง</p>
  ) : (
    <Table label="ช่องทางของแบรนด์" columns={['ช่องทาง', 'สถานะ', 'รายละเอียด', '']}>
      <Table.Body>
        {channels.map((channel) => (
          <ChannelRow key={channel.id} channel={channel} onAct={onAct} />
        ))}
      </Table.Body>
    </Table>
  )

function ChannelRow({
  channel,
  onAct,
}: {
  channel: Channel
  onAct: (action: ChannelAction, channel: Channel) => void
}) {
  const { type, verification, foundAt, check } = channel
  const name = channelName(channel)
  const lines = [
    verification?.status === 'withdrawn'
      ? `เหตุผลที่ยกเลิก: ${verification.withdrawalReason}`
      : verification &&
        `ตรวจเมื่อ ${formatDay(verification.verifiedAt)} ใช้ได้ถึง ${formatDay(verification.validUntil)}`,
    verification && foundAt && `พบรหัสที่: ${foundAt}`,
    check?.status === 'waiting' &&
      check.submittedAt &&
      `ขอตรวจเมื่อ ${formatTime(check.submittedAt)}`,
    check?.refusalReason && `เหตุผลที่ไม่ผ่าน: ${check.refusalReason}`,
  ].filter((line): line is string => !!line)
  const button = (action: ChannelAction, label: string) => (
    <Button
      variant="quiet"
      size="small"
      aria-label={`${label} – ${name}`}
      onClick={() => onAct(action, channel)}
    >
      {label}
    </Button>
  )
  return (
    <Table.Row>
      <Table.Head>
        {channelTypeName(type)}
        <Address address={channel.address} />
      </Table.Head>
      <Table.Cell>
        <span className="flex flex-wrap gap-1.5">
          {channelStates(channel).map((state) => (
            <Status key={state.name} tone={state.tone}>
              {state.name}
            </Status>
          ))}
        </span>
      </Table.Cell>
      <Table.Cell wide className="text-sm wrap-anywhere whitespace-pre-line">
        {lines.map((line) => (
          <span key={line} className="block">
            {line}
          </span>
        ))}
      </Table.Cell>
      <Table.Cell>
        <div className="flex flex-wrap gap-2 md:justify-end">
          {check?.status === 'waiting' && (
            <>
              {button('verify', 'กรอกรหัส')}
              {button('refuse', 'ไม่ผ่าน')}
            </>
          )}
          {verification?.status === 'verified' && button('withdraw_channel', 'ยกเลิกผลตรวจ')}
        </div>
      </Table.Cell>
    </Table.Row>
  )
}

/** An owner chose this address, so the host stands out, and the page it opens learns nothing about this one. */
function Address({ address }: { address: string }) {
  const [, host, rest] = /^https:\/\/([^/?#]+)(.*)$/.exec(address) ?? []
  // Never a link to anything else than a web page.
  if (!host) return <span className="block font-normal wrap-anywhere">{address}</span>
  return (
    <a
      href={address}
      target="_blank"
      rel="noopener noreferrer"
      className="block min-w-44 font-normal wrap-anywhere underline decoration-input underline-offset-4"
    >
      https://<strong>{host}</strong>
      {rest}
      <ExternalLink className="ml-1 inline size-3.5" />
      <span className="sr-only"> (เปิดในแท็บใหม่)</span>
    </a>
  )
}
