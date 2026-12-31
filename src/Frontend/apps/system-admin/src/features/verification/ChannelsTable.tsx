import { Button, Status, Table } from '@origin/ui'
import { ExternalLink } from 'lucide-react'
import { Link } from 'react-router'
import { formatTime } from '../../shared/time'
import { channelState, channelTypeName, reviewCauseName } from './labels'
import type { Channel } from './queries'

export const channelName = ({ type, address }: Channel) => `${channelTypeName(type)} ${address}`

export type ChannelAction = 'review' | 'pass' | 'refuse'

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
    <Table label="ช่องทางของแบรนด์" columns={['ช่องทาง', 'สถานะ', 'การตรวจสอบและเหตุผล', '']}>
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
  const { type, address, status } = channel
  const name = channelName(channel)
  const state = channelState(status)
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
        <Address address={address} />
      </Table.Head>
      <Table.Cell>
        <Status tone={state.tone}>{state.name}</Status>
      </Table.Cell>
      <Table.Cell wide className="text-sm wrap-anywhere">
        <ReviewText channel={channel} />
      </Table.Cell>
      <Table.Cell>
        <div className="flex flex-wrap gap-2 md:justify-end">
          {status === 'live' && button('review', 'นำเข้าตรวจสอบ')}
          {status === 'review' && (
            <>
              {button('pass', 'ให้ผ่าน')}
              {button('refuse', 'ไม่ให้ผ่าน')}
            </>
          )}
        </div>
      </Table.Cell>
    </Table.Row>
  )
}

/** The latest review of the current address. Operators are known here only by an ID, as in the audit records. */
function ReviewText({ channel }: { channel: Channel }) {
  const { reviewCause, reviewReason, reviewBy, reviewAt, otherBrands } = channel
  const { decidedAt, decidedBy, decisionReason } = channel
  if (!reviewCause) return 'ไม่มีรายการตรวจสอบของที่อยู่นี้'
  return (
    <span className="block space-y-2">
      <span className="block">
        เข้าตรวจสอบ{reviewAt && `เมื่อ ${formatTime(reviewAt)}`}: {reviewCauseName(reviewCause)}
        {reviewReason && <span className="block whitespace-pre-line">เหตุผล: {reviewReason}</span>}
        {reviewBy && <span className="block text-muted-foreground">โดยผู้ดูแล {reviewBy}</span>}
      </span>
      {otherBrands.length > 0 && (
        <span className="block">
          แบรนด์อื่นที่ใช้ที่อยู่นี้:
          {otherBrands.map(({ id, name }) => (
            <Link
              key={id}
              to={`/brands/${id}/verification`}
              className="block w-fit underline decoration-input underline-offset-4"
            >
              {name}
            </Link>
          ))}
        </span>
      )}
      {decidedAt && (
        <span className="block">
          {/* Only a refusal has a reason. */}
          {decisionReason ? 'ไม่ผ่าน' : 'ผ่าน'}เมื่อ {formatTime(decidedAt)}
          {decisionReason && (
            <span className="block whitespace-pre-line">เหตุผล: {decisionReason}</span>
          )}
          <span className="block text-muted-foreground">โดยผู้ดูแล {decidedBy}</span>
        </span>
      )}
    </span>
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
