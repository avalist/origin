import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError } from '@origin/api-client'
import { Button, ConfirmDialog, Facts, PageHeader, Panel, Status } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Lock, LockOpen, Trash2 } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, useLocation, useParams } from 'react-router'
import { api } from '../../shared/api'
import { isLost } from '../../shared/is-lost'
import {
  isEnded,
  placesText,
  seasonDays,
  seasonQuery,
  seasonState,
  type Season,
} from '../../shared/season'
import { formatDate, today } from '../../shared/time'
import { seasonErrors } from './labels'
import { keepSeason, seasonsQuery } from './queries'
import { SeasonForm } from './SeasonForm'

const back = (
  <Link to="/seasons" className="underline underline-offset-4">
    เทศกาลทั้งหมด
  </Link>
)

export function NewSeasonPage() {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => heading.current?.focus(), [])
  const [created, setCreated] = useState<Season>()

  // The form is gone by then, so that it does not ask about what was typed in it.
  if (created)
    return (
      <Navigate
        to={`/seasons/${created.id}`}
        replace
        state={{ notice: 'สร้างเทศกาลเป็นแบบร่างแล้ว เปิดรับคำขอเมื่อพร้อม' }}
      />
    )
  return (
    <div className="max-w-2xl space-y-4">
      <title>สร้างเทศกาล | Coffee Collective</title>
      <PageHeader
        title="สร้างเทศกาล"
        headingRef={heading}
        back={back}
        description="บันทึกเป็นแบบร่างก่อน แบรนด์จะเห็นเมื่อเปิดรับคำขอ"
      />
      <Panel flush title="ข้อมูลเทศกาล">
        <SeasonForm onSaved={setCreated} focusTop={() => heading.current?.focus()} />
      </Panel>
    </div>
  )
}

export function SeasonPage() {
  const { id = '' } = useParams()
  return <OneSeason key={id} id={id} />
}

type Action = 'open' | 'close' | 'delete'

function OneSeason({ id }: { id: string }) {
  const client = useQueryClient()
  const heading = useRef<HTMLHeadingElement>(null)
  const focusTop = () => heading.current?.focus()
  useEffect(() => heading.current?.focus(), [])
  const query = useQuery(seasonQuery(id))
  const season = isLost(query.error) ? undefined : query.data

  const { notice: first = '' } = (useLocation().state ?? {}) as { notice?: string }
  const [notice, setNotice] = useState(first)
  const [isUnsaved, setIsUnsaved] = useState(false)
  const [asking, setAsking] = useState<{ action: 'close' | 'delete'; version: number }>()

  const act = useMutation({
    mutationFn: async ({ action, version }: { action: Action; version: number }) => {
      if (action === 'delete')
        await api.delete('/api/v1/admin/seasons/{id}', { path: { id }, query: { version } })
      else
        await keepSeason(
          client,
          action === 'open'
            ? await api.post('/api/v1/admin/seasons/{id}/open', { path: { id }, body: { version } })
            : await api.post('/api/v1/admin/seasons/{id}/close', {
                path: { id },
                body: { version },
              }),
        )
    },
    onSuccess: (_, { action }) => {
      if (action === 'open') setNotice('เปิดรับคำขอแล้ว')
      else if (action === 'close') setNotice('ปิดรับคำขอแล้ว')
    },
    onSettled: (_, error, { action }) => {
      void client.invalidateQueries({ queryKey: seasonsQuery.queryKey })
      // The deleted season would only be unknown.
      if (action === 'delete' && !error) return
      if (error) void client.invalidateQueries({ queryKey: seasonQuery(id).queryKey })
      setAsking(undefined)
      focusTop()
    },
  })
  const start = (action: Action, version: number) => {
    if (act.isPending) return
    setNotice('')
    act.mutate({ action, version })
  }
  /** Keeps the version that the operator saw, so that a newer one is refused. */
  const ask = (action: 'close' | 'delete', version: number) => {
    setNotice('')
    act.reset()
    setAsking({ action, version })
  }

  if (act.isSuccess && act.variables.action === 'delete')
    return <Navigate to="/seasons" replace state={{ notice: 'ลบเทศกาลแล้ว' }} />

  const state = season && seasonState(season)
  const question =
    questions[asking?.action ?? (act.variables?.action === 'delete' ? 'delete' : 'close')]
  return (
    <div className="space-y-4">
      <title>{`${season?.name ?? 'เทศกาล'} | Coffee Collective`}</title>
      <PageHeader
        title={season?.name ?? 'เทศกาล'}
        headingRef={heading}
        back={back}
        notice={notice}
        description={
          state && (
            <>
              <Status tone={state.tone}>{state.name}</Status> {state.text}
            </>
          )
        }
        actions={
          season && (
            <Actions
              season={season}
              isUnsaved={isUnsaved}
              isOpening={act.isPending && act.variables.action === 'open'}
              onOpen={() => start('open', season.version)}
              onAsk={(action) => ask(action, season.version)}
            />
          )
        }
      />
      <ErrorAlert
        error={act.error}
        texts={seasonErrors}
        hint={
          act.error instanceof ApiConnectionError
            ? 'อาจทำรายการไปแล้ว ดูสถานะล่าสุดก่อนลองอีกครั้ง'
            : undefined
        }
      />
      <LoadState query={{ ...query, data: season }} loading="กำลังโหลดเทศกาล" texts={seasonErrors} />
      {season && (
        <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,42rem)_minmax(0,24rem)]">
          <Panel flush title="ข้อมูลเทศกาล">
            {isEnded(season) ? (
              <SeasonFacts season={season} />
            ) : (
              <SeasonForm
                season={season}
                onUnsaved={setIsUnsaved}
                onSubmit={() => {
                  act.reset()
                  setNotice('')
                }}
                onSaved={() => setNotice('บันทึกแล้ว')}
                focusTop={focusTop}
              />
            )}
          </Panel>
          <Requests season={season} />
        </div>
      )}
      <ConfirmDialog
        title={question.title}
        action={question.action}
        cancel={question.cancel}
        open={!!asking}
        loading={act.isPending}
        onCancel={() => setAsking(undefined)}
        onConfirm={() => asking && start(asking.action, asking.version)}
        onClosed={focusTop}
      >
        <p>{question.text}</p>
      </ConfirmDialog>
    </div>
  )
}

const questions = {
  close: {
    title: 'ปิดรับคำขอใช่ไหม',
    action: 'ยืนยันปิดรับคำขอ',
    cancel: 'เปิดรับต่อ',
    text: 'แบรนด์จะขอเข้าร่วมใหม่ไม่ได้ สินค้าที่อนุมัติแล้วยังแสดงตามเดิม คำขอที่เคยส่งแล้วยังแก้ ส่งอีกครั้ง และอนุมัติได้จนเทศกาลจบ เปิดรับอีกครั้งได้จนถึงวันสุดท้ายที่รับคำขอ',
  },
  delete: {
    title: 'ลบเทศกาลนี้ใช่ไหม',
    action: 'ยืนยันลบ',
    cancel: 'เก็บเทศกาลไว้',
    text: 'แบบร่างนี้จะหายไปถาวร และวันของเทศกาลจะว่างให้เทศกาลอื่น',
  },
}

/** What the state allows, apart from changing the content. */
function Actions({
  season,
  isUnsaved,
  isOpening,
  onOpen,
  onAsk,
}: {
  season: Season
  isUnsaved: boolean
  isOpening: boolean
  onOpen: () => void
  onAsk: (action: 'close' | 'delete') => void
}) {
  const { status, lastRequestDay } = season
  if (isEnded(season)) return null
  const obstacle =
    status === 'open'
      ? undefined
      : lastRequestDay < today()
        ? 'วันสุดท้ายที่รับคำขอผ่านไปแล้ว เปลี่ยนวันและบันทึกก่อน จึงจะเปิดรับได้'
        : isUnsaved
          ? 'บันทึกสิ่งที่แก้ก่อน จึงจะเปิดรับได้'
          : undefined
  return (
    <div className="space-y-1">
      <div className="flex flex-wrap gap-2">
        {status !== 'open' && (
          <Button
            variant="quiet"
            disabled={!!obstacle}
            aria-describedby={obstacle ? 'open-obstacle' : undefined}
            loading={isOpening}
            onClick={onOpen}
          >
            <LockOpen />
            เปิดรับคำขอ
          </Button>
        )}
        {status === 'open' && (
          <Button variant="quiet" onClick={() => onAsk('close')}>
            <Lock />
            ปิดรับคำขอ
          </Button>
        )}
        {status === 'draft' && (
          <Button variant="quiet" onClick={() => onAsk('delete')}>
            <Trash2 />
            ลบ
          </Button>
        )}
      </div>
      {obstacle && (
        <p id="open-obstacle" className="text-sm text-muted-foreground">
          {obstacle}
        </p>
      )}
    </div>
  )
}

const SeasonFacts = ({ season }: { season: Season }) => (
  <Facts
    items={[
      ['ชื่อเทศกาล', season.name],
      ['ข้อความแนะนำ', season.text],
      ['ช่วงวัน', seasonDays(season)],
      ['รับคำขอถึง', formatDate(season.lastRequestDay)],
      ['จำนวนสินค้า', `อนุมัติได้ ${season.productLimit} สินค้า`],
    ]}
  />
)

const Requests = ({ season }: { season: Season }) => (
  <Panel title="คำขอของแบรนด์">
    {season.status === 'draft' ? (
      <p>ยังไม่มีคำขอ เพราะยังไม่เคยเปิดรับ</p>
    ) : (
      <>
        <p>{placesText(season)}</p>
        <ul className="space-y-2">
          <li>
            <Link
              to={`/campaigns?seasonId=${season.id}`}
              className="font-medium underline underline-offset-4"
            >
              รอการตรวจสอบ {season.waitingCount} คำขอ
            </Link>
          </li>
          <li>
            <Link
              to={`/campaigns?filter=approved&seasonId=${season.id}`}
              className="font-medium underline underline-offset-4"
            >
              อนุมัติแล้ว {season.approvedCount} คำขอ
            </Link>
          </li>
        </ul>
      </>
    )}
  </Panel>
)
