import { useForm, type FieldValues } from 'react-hook-form'
import { api } from '../../shared/api'
import { ReviewForm, type FormProps } from '../../shared/ReviewForm'
import { channelName, type ChannelAction } from './ChannelsTable'
import { reviewErrors } from './labels'
import { useDecision, type Channel } from './queries'
import { ReasonForm } from './ReasonForm'

const overText = 'ช่องทางนี้เปลี่ยนไปแล้ว'

/** Puts a channel into review, or decides one in review. The server compares the version that the operator saw. */
export function ChannelForm({
  kind,
  seen,
  current,
  ...formProps
}: {
  kind: ChannelAction
  /** The channel as it was when the form was opened. */
  seen: Channel
  /** The same channel now. Gone if the owner removed it. */
  current?: Channel
} & FormProps) {
  const { id: channelId, version } = seen
  const path = { id: formProps.brandId, channelId }
  const name = channelName(seen)
  const isOver = current?.version !== version

  if (kind === 'pass')
    return (
      <PassForm
        {...formProps}
        name={name}
        otherBrands={(current ?? seen).otherBrands}
        isOver={isOver}
        send={() =>
          api.post('/api/v1/admin/brands/{id}/channels/{channelId}/decide', {
            path,
            body: { version, decision: 'passed', reason: null },
          })
        }
      />
    )
  if (kind === 'refuse')
    return (
      <ReasonForm
        {...formProps}
        title={`ไม่ให้ ${name} ผ่าน`}
        consequence="ช่องทางนี้จะยังถูกซ่อน และเจ้าของจะได้รับแจ้ง ผลที่บันทึกแล้วแก้ไขไม่ได้ แต่เจ้าของเปลี่ยนที่อยู่ หรือนำออกแล้วเพิ่มใหม่ เพื่อให้ตรวจสอบอีกครั้งได้"
        action="บันทึกว่าไม่ผ่าน"
        saved={`บันทึกว่า ${name} ไม่ผ่านแล้ว`}
        isOver={isOver}
        overText={overText}
        send={({ reason }) =>
          api.post('/api/v1/admin/brands/{id}/channels/{channelId}/decide', {
            path,
            body: { version, decision: 'refused', reason },
          })
        }
      />
    )
  return (
    <ReasonForm
      {...formProps}
      title={`นำ ${name} เข้าตรวจสอบ`}
      consequence="ช่องทางนี้จะถูกซ่อนทันทีจนกว่าจะผ่านการตรวจสอบ และเจ้าของจะได้รับแจ้ง"
      action="นำเข้าตรวจสอบ"
      saved={`นำ ${name} เข้าตรวจสอบแล้ว ช่องทางนี้ถูกซ่อนจนกว่าจะผ่าน`}
      isOver={isOver}
      overText={overText}
      send={({ reason }) =>
        api.post('/api/v1/admin/brands/{id}/channels/{channelId}/review', {
          path,
          body: { version, reason },
        })
      }
    />
  )
}

/** Another brand with the same address does not prevent passing, but the operator is told. */
function PassForm({
  brandId,
  name,
  otherBrands,
  send,
  onSaved,
  ...props
}: {
  name: string
  otherBrands: Channel['otherBrands']
  send: () => Promise<unknown>
  isOver: boolean
} & FormProps) {
  const form = useForm()
  const decision = useDecision<FieldValues>(brandId, send, () =>
    onSaved(`บันทึกว่า ${name} ผ่านแล้ว ช่องทางนี้ใช้งานได้`),
  )
  return (
    <ReviewForm
      {...props}
      title={`ให้ ${name} ผ่าน`}
      description={<p>ช่องทางนี้จะใช้งานได้ทันที และเจ้าของจะได้รับแจ้ง ผลนี้ไม่ได้ยืนยันว่าแบรนด์เป็นเจ้าของหน้านั้น</p>}
      action="บันทึกว่าผ่าน"
      form={form}
      decision={decision}
      texts={reviewErrors}
      overText={overText}
    >
      {otherBrands.length > 0 && (
        <p className="font-medium wrap-anywhere">
          แบรนด์อื่นใช้ที่อยู่นี้ด้วย: {otherBrands.map((brand) => brand.name).join(', ')}{' '}
          ช่องทางของแบรนด์เหล่านั้นไม่เปลี่ยน
        </p>
      )}
    </ReviewForm>
  )
}
