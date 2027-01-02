import { ErrorAlert, LoadState } from '@origin/account'
import { ApiConnectionError } from '@origin/api-client'
import { Button, ConfirmDialog, PageHeader, Status } from '@origin/ui'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Ban, Trash2, Undo2 } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, useNavigate, useParams } from 'react-router'
import { useLostAccess } from '../../shared/access'
import { api } from '../../shared/api'
import { InactiveNotice } from '../../shared/InactiveNotice'
import { CampaignEditor } from './CampaignEditor'
import { CampaignReader } from './CampaignReader'
import { campaignErrors, campaignState, closedText, typeName } from './labels'
import { campaignQuery, campaignsKey, keepCampaign, optionsQuery, type Campaign } from './queries'

type Action = 'take_back' | 'cancel' | 'delete'

/** One request of the brand, or the form for a new one at `/campaigns/new`. */
export function CampaignPage() {
  const { id = '' } = useParams()
  const isNew = id === 'new'
  const client = useQueryClient()
  const navigate = useNavigate()
  const heading = useRef<HTMLHeadingElement>(null)
  const focusTop = () => heading.current?.focus()
  useEffect(() => heading.current?.focus(), [])

  const options = useQuery(optionsQuery)
  const query = useQuery({ ...campaignQuery(id), enabled: !isNew })
  const isLost = useLostAccess(query.error ?? options.error, campaignsKey)
  const campaign = isLost ? undefined : query.data
  const known = isLost ? undefined : options.data

  const [notice, setNotice] = useState('')
  const [asking, setAsking] = useState<Action>()
  /** Why the form could not be saved, for when it is gone because the request can no longer be changed. */
  const [failure, setFailure] = useState<Error>()
  /** The ID that a new request got here. Its form stays the same one. */
  const [createdId, setCreatedId] = useState<string>()

  const act = useMutation({
    mutationFn: async ({ action, campaign }: { action: Action; campaign: Campaign }) => {
      const { id, version } = campaign
      const seen = { path: { id }, body: { version } }
      if (action === 'delete')
        await api.delete('/api/v1/brand/campaigns/{id}', { path: { id }, query: { version } })
      else
        await keepCampaign(
          client,
          action === 'cancel'
            ? await api.post('/api/v1/brand/campaigns/{id}/cancel', seen)
            : await api.post('/api/v1/brand/campaigns/{id}/take-back', seen),
        )
    },
    onSuccess: (_, { action }) => {
      if (action === 'take_back') setNotice('นำกลับมาแล้ว แก้ไขแล้วส่งให้ตรวจสอบอีกครั้ง')
      else if (action === 'cancel') setNotice('ยกเลิกแคมเปญแล้ว')
    },
    onSettled: (_, error, { action }) => {
      // The list reads itself again. The deleted request would only be unknown.
      if (action === 'delete' && !error) return
      void client.invalidateQueries({ queryKey: campaignsKey })
      setAsking(undefined)
      focusTop()
    },
  })
  const start = (action: Action) => {
    if (!campaign || act.isPending) return
    setNotice('')
    setFailure(undefined)
    act.mutate({ action, campaign })
  }
  const ask = (action: Action) => {
    setNotice('')
    act.reset()
    setAsking(action)
  }

  // The form is gone by then, so that it does not ask about what was typed in it.
  if (act.isSuccess && act.variables.action === 'delete')
    return <Navigate to="/campaigns" replace state={{ notice: 'ลบแบบร่างแล้ว' }} />

  const state = campaign && campaignState(campaign)
  const asked = asking ?? act.variables?.action ?? 'cancel'
  const question = questions[asked]
  const isEditable =
    isNew || (!!campaign && ['draft', 'returned', 'taken_back'].includes(campaign.status))
  return (
    <div className="space-y-4">
      <title>แคมเปญ | Coffee Collective</title>
      <PageHeader
        title={campaign ? typeName(campaign.type) : isNew ? 'ขอแคมเปญใหม่' : 'แคมเปญ'}
        headingRef={heading}
        back={
          <Link to="/campaigns" className="underline underline-offset-4">
            แคมเปญทั้งหมด
          </Link>
        }
        notice={notice}
        description={
          state ? (
            <>
              <Status tone={state.tone}>{state.name}</Status> {state.next}
            </>
          ) : (
            isNew && 'กรอกแล้วบันทึกไว้ก่อน หรือส่งให้ผู้ดูแลระบบตรวจสอบได้เลย'
          )
        }
        actions={
          campaign && <Actions campaign={campaign} act={act} onTakeBack={start} onAsk={ask} />
        }
      />
      <InactiveNotice />
      {known && !known.isOpen && (
        <p>
          <Status tone="wait">ยังไม่เปิด</Status> {closedText}
        </p>
      )}
      <ErrorAlert
        error={act.error ?? (isEditable ? null : (failure ?? null))}
        texts={campaignErrors}
        hint={
          act.error instanceof ApiConnectionError
            ? 'อาจทำรายการไปแล้ว ดูสถานะล่าสุดก่อนลองอีกครั้ง'
            : undefined
        }
      />
      {!isNew && (
        <LoadState
          query={{ ...query, data: campaign }}
          loading="กำลังโหลดแคมเปญ"
          texts={campaignErrors}
        />
      )}
      {(isNew || campaign) && (
        <LoadState
          query={{ ...options, data: known }}
          loading="กำลังโหลดข้อมูลสำหรับแคมเปญ"
          texts={campaignErrors}
        />
      )}
      {isEditable && !isLost && known && (
        <CampaignEditor
          key={id === createdId ? 'new' : id}
          campaign={campaign}
          options={known}
          onCreated={(newId) => {
            setCreatedId(newId)
            void navigate(`/campaigns/${newId}`, { replace: true })
          }}
          onFailed={setFailure}
          onSent={() => {
            act.reset()
            setFailure(undefined)
            setNotice('ส่งให้ตรวจสอบแล้ว เราจะส่งอีเมลเมื่อมีผล')
            focusTop()
          }}
          focusTop={focusTop}
        />
      )}
      {campaign && !isEditable && <CampaignReader campaign={campaign} options={known} />}
      <ConfirmDialog
        title={question.title}
        action={question.action}
        cancel={question.cancel}
        open={!!asking}
        loading={act.isPending}
        onCancel={() => setAsking(undefined)}
        onConfirm={() => asking && start(asking)}
        onClosed={focusTop}
      >
        <p>{question.text}</p>
        {asked === 'take_back' && campaign?.season && (
          <p>ที่ของสินค้านี้ในเทศกาลจะว่างให้แบรนด์อื่นทันที และอาจเต็มก่อนที่คำขอนี้จะได้รับอนุมัติอีกครั้ง</p>
        )}
      </ConfirmDialog>
    </div>
  )
}

const questions: Record<Action, { title: string; action: string; cancel: string; text: string }> = {
  take_back: {
    title: 'นำแคมเปญกลับมาแก้ใช่ไหม',
    action: 'ยืนยันนำกลับมา',
    cancel: 'คงการอนุมัติไว้',
    text: 'แคมเปญจะไม่ได้รับอนุมัติแล้ว และต้องส่งให้ตรวจสอบใหม่',
  },
  cancel: {
    title: 'ยกเลิกแคมเปญนี้ใช่ไหม',
    action: 'ยืนยันยกเลิก',
    cancel: 'เก็บแคมเปญไว้',
    text: 'แคมเปญจะสิ้นสุดทันที และนำกลับมาใช้อีกไม่ได้ หากเปลี่ยนใจต้องขอแคมเปญใหม่',
  },
  delete: {
    title: 'ลบแบบร่างนี้ใช่ไหม',
    action: 'ยืนยันลบ',
    cancel: 'เก็บแบบร่างไว้',
    text: 'แบบร่างจะหายไปถาวร',
  },
}

/** What the state allows, apart from changing and sending. */
function Actions({
  campaign: { status, phase },
  act,
  onTakeBack,
  onAsk,
}: {
  campaign: Campaign
  act: { isPending: boolean; variables?: { action: Action } }
  onTakeBack: (action: 'take_back') => void
  onAsk: (action: Action) => void
}) {
  const isOpen = ['submitted', 'returned', 'taken_back'].includes(status)
  const isUpcoming = phase === 'upcoming'
  return (
    <div className="flex flex-wrap gap-2">
      {(status === 'submitted' || isUpcoming) && (
        <Button
          variant="quiet"
          loading={act.isPending && act.variables?.action === 'take_back'}
          // Only an approval is lost, so a waiting request needs no question.
          onClick={() => (isUpcoming ? onAsk : onTakeBack)('take_back')}
        >
          <Undo2 />
          นำกลับมาแก้
        </Button>
      )}
      {(isOpen || isUpcoming || phase === 'running') && (
        <Button variant="quiet" onClick={() => onAsk('cancel')}>
          <Ban />
          ยกเลิกแคมเปญ
        </Button>
      )}
      {status === 'draft' && (
        <Button variant="quiet" onClick={() => onAsk('delete')}>
          <Trash2 />
          ลบแบบร่าง
        </Button>
      )}
    </div>
  )
}
