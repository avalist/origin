import { Field, FieldError, Input, Select, Textarea } from '@origin/ui'
import { useId, type ReactNode } from 'react'
import { Link } from 'react-router'
import {
  countSharing,
  hasStory,
  isOver,
  isSeasonal,
  lastDayOf,
  latestStart,
  longestText,
  periodsOf,
  withType,
  type CampaignValues,
  type Field as FieldName,
  type Problems,
} from './campaign-values'
import { formatDay } from '../../shared/labels'
import { formatDays, isFull, placesText, seasonText, typeDescription, typeName } from './labels'
import { campaignImageUrl, type Campaign, type CampaignOptions, type Season } from './queries'

/** Everything that the owner fills in. The rest follows once the type is chosen. */
export function CampaignFields({
  campaign,
  values,
  problems,
  options,
  season,
  onChange,
}: {
  /** Absent before the first save. Afterwards the type cannot change. */
  campaign?: Campaign
  values: CampaignValues
  problems: Problems
  options: CampaignOptions
  /** The one that it joins, once it is chosen. */
  season: Season | undefined
  onChange: (field: FieldName, next: CampaignValues) => void
}) {
  const { type, text, firstDay, days } = values
  const periods = periodsOf(type, options)
  const lastDay = lastDayOf(values)
  const textLength = text.trim().length
  return (
    <>
      {campaign ? (
        <p>
          <span className="font-semibold">{typeName(type)}</span>{' '}
          <span className="block text-sm text-muted-foreground">{typeDescription(type)}</span>
        </p>
      ) : (
        <Radios
          legend="ประเภท (เปลี่ยนภายหลังไม่ได้)"
          value={type}
          error={problems.type}
          onChange={(next) => onChange('type', withType(values, next, options))}
          choices={options.types.map((option) => ({
            value: option.type,
            isDisabled: isSeasonal(option.type) && options.seasons.length === 0,
            label: (
              <>
                <span className="font-medium">{typeName(option.type)}</span>{' '}
                <span className="block text-sm text-muted-foreground">
                  {typeDescription(option.type)}{' '}
                  {!isSeasonal(option.type)
                    ? `นาน ${option.periods.join(' หรือ ')} วัน`
                    : options.seasons.length === 0 && 'ตอนนี้ไม่มีเทศกาลที่เปิดรับคำขอ จึงเลือกไม่ได้'}
                </span>
              </>
            ),
          }))}
        />
      )}
      {type && (
        <>
          {isSeasonal(type) && (
            <SeasonChoice {...{ campaign, values, problems, options, season, onChange }} />
          )}
          <Products {...{ campaign, values, problems, options, onChange }} />
          {hasStory(type) && (
            <>
              <Images {...{ values, problems, options, onChange }} />
              <div className="space-y-1">
                <Field label="เรื่องสั้นของแบรนด์" error={problems.text}>
                  {(control) => (
                    <Textarea
                      {...control}
                      rows={4}
                      value={text}
                      onChange={({ target }) =>
                        // The place shows one paragraph.
                        onChange('text', {
                          ...values,
                          text: target.value.replace(/[\r\n\u2028\u2029]+/g, ' '),
                        })
                      }
                    />
                  )}
                </Field>
                <p
                  className={`text-sm ${textLength > longestText ? 'text-status-stop' : 'text-muted-foreground'}`}
                >
                  {textLength} จาก {longestText} ตัวอักษร อย่างน้อย 20
                </p>
              </div>
            </>
          )}
          {periods.length > 1 && (
            <Radios
              legend="ระยะเวลา"
              isRow
              value={String(days ?? '')}
              error={problems.days}
              onChange={(next) => onChange('days', { ...values, days: Number(next) })}
              choices={periods.map((period) => ({
                value: String(period),
                label: `${period} วัน`,
              }))}
            />
          )}
          {isSeasonal(type) ? (
            <p className="rounded-thumb bg-ivory-cream px-3 py-2 text-sm">{seasonText}</p>
          ) : (
            <>
              <div className="space-y-1">
                <Field label="วันเริ่ม" error={problems.firstDay}>
                  {(control) => (
                    <Input
                      {...control}
                      type="date"
                      value={firstDay}
                      min={options.firstDay}
                      max={latestStart(values, options)}
                      onChange={({ target }) =>
                        onChange('firstDay', { ...values, firstDay: target.value })
                      }
                    />
                  )}
                </Field>
                <p className="text-sm text-muted-foreground">
                  {lastDay
                    ? `วันสุดท้าย ${formatDay(lastDay)} รวม ${days} วัน`
                    : `เริ่มได้ตั้งแต่ ${formatDay(options.firstDay)} และต้องจบภายใน ${formatDay(options.lastDay)}`}
                </p>
              </div>
              <Sharing count={countSharing(values, options)} />
            </>
          )}
        </>
      )}
    </>
  )
}

/** The season, which cannot change after the first save, and whether the request can still join it. */
function SeasonChoice({
  campaign,
  values,
  problems,
  options,
  season,
  onChange,
}: PartProps & { season: Season | undefined }) {
  const free = options.seasons.filter(({ campaignId }) => !campaignId)
  const notes = season ? seasonNotes(season, campaign, options) : []
  return (
    <div className="space-y-2">
      {campaign
        ? season && (
            <div>
              <p className="font-medium">เทศกาล</p>
              <SeasonFacts season={season} />
            </div>
          )
        : options.seasons.length > 0 && (
            <>
              {free.length > 0 ? (
                <Radios
                  legend="เทศกาล (เปลี่ยนภายหลังไม่ได้)"
                  value={values.seasonId}
                  error={problems.seasonId}
                  onChange={(seasonId) => onChange('seasonId', { ...values, seasonId })}
                  choices={free.map((option) => ({
                    value: option.id,
                    label: <SeasonFacts season={option} />,
                  }))}
                />
              ) : (
                <p className="font-medium">เทศกาล</p>
              )}
              {options.seasons.map(
                ({ id, name, campaignId }) =>
                  campaignId && (
                    <p key={id} className="wrap-anywhere">
                      {name}: แบรนด์มีคำขอแล้ว{' '}
                      <PageLink to={`/campaigns/${campaignId}`}>เปิดคำขอเดิม</PageLink>
                    </p>
                  ),
              )}
            </>
          )}
      {!campaign && free.length === 0 && (
        <>
          <p>ตอนนี้ไม่มีเทศกาลอื่นที่ขอเข้าร่วมได้</p>
          {problems.seasonId && <FieldError id="no-seasons">{problems.seasonId}</FieldError>}
        </>
      )}
      {notes.map((note) => (
        <p key={note} className="rounded-thumb bg-status-wait-bg px-3 py-2 text-status-wait">
          {note}
        </p>
      ))}
    </div>
  )
}

/** Inside a label, so it has only inline elements. */
const SeasonFacts = ({ season }: { season: Season }) => (
  <>
    <span className="font-medium wrap-anywhere">{season.name}</span>{' '}
    <span className="block text-sm text-muted-foreground">
      {formatDays(season.firstDay, season.lastDay)}
    </span>{' '}
    <span className="block text-sm text-muted-foreground">
      ส่งคำขอใหม่ได้ถึง {formatDay(season.lastRequestDay)}
    </span>{' '}
    <span className="block text-sm text-muted-foreground">
      {placesText(season)}
      {isFull(season) && ' ตอนนี้เต็มแล้ว'}
    </span>
  </>
)

/** What the owner should know before sending. The server decides again. */
function seasonNotes(season: Season, campaign: Campaign | undefined, options: CampaignOptions) {
  const wasSent = !!campaign?.sentAt
  if (isOver(season, options))
    return [`เทศกาลนี้จบแล้ว จึงส่งคำขอนี้ไม่ได้อีก ${wasSent ? 'ยกเลิกคำขอได้' : 'ลบแบบร่างได้'}`]
  if (!season.takesRequests && !wasSent) return ['เทศกาลนี้ไม่รับคำขอใหม่แล้ว จึงส่งแบบร่างนี้ไม่ได้']
  return [
    ...(season.takesRequests
      ? []
      : ['เทศกาลนี้ไม่รับคำขอใหม่แล้ว แต่คำขอนี้เคยส่งแล้ว จึงแก้และส่งอีกครั้งได้จนถึงวันสุดท้ายของเทศกาล']),
    ...(isFull(season)
      ? [
          `ตอนนี้เทศกาลนี้เต็มแล้ว ส่งคำขอไว้รอที่ว่างได้ ระหว่างรอ คำขอนี้นับรวมใน ${options.openLimit} แคมเปญที่แบรนด์มีได้พร้อมกัน`,
        ]
      : []),
  ]
}

type PartProps = Pick<
  Parameters<typeof CampaignFields>[0],
  'campaign' | 'values' | 'problems' | 'options' | 'onChange'
>

function Products({ campaign, values, problems, options, onChange }: PartProps) {
  const [first, second] = values.productIds
  if (options.products.length === 0 && !first)
    return (
      <div className="space-y-1">
        <p>
          ยังไม่มีสินค้าที่ลูกค้าเห็นได้ตอนนี้ <PageLink to="/products">เผยแพร่สินค้าก่อน</PageLink>
        </p>
        {problems.productIds && <FieldError id="no-products">{problems.productIds}</FieldError>}
      </div>
    )
  const choose = (next: CampaignValues['productIds']) =>
    onChange('productIds', { ...values, productIds: next })
  /** What was chosen earlier stays in the list, so that the owner sees what to replace. */
  const choices = (chosen: string, other: string) => [
    ...options.products.filter(({ id }) => id !== other),
    ...(chosen && !options.products.some(({ id }) => id === chosen)
      ? [{ id: chosen, title: `${titleOf(campaign, chosen)} (ลูกค้าไม่เห็นตอนนี้)` }]
      : []),
  ]
  return (
    <>
      <Field label={hasStory(values.type) ? 'สินค้ารายการแรก' : 'สินค้า'} error={problems.productIds}>
        {(control) => (
          <Select
            {...control}
            className="block w-full"
            value={first}
            onChange={({ target }) => choose([target.value, second])}
          >
            <option value="">เลือกสินค้า</option>
            {choices(first, second).map(({ id, title }) => (
              <option key={id} value={id}>
                {title}
              </option>
            ))}
          </Select>
        )}
      </Field>
      {hasStory(values.type) && (
        <Field label="สินค้ารายการที่สอง (ไม่บังคับ)">
          {(control) => (
            <Select
              {...control}
              className="block w-full"
              value={second}
              onChange={({ target }) => choose([first, target.value])}
            >
              <option value="">ไม่มี</option>
              {choices(second, first).map(({ id, title }) => (
                <option key={id} value={id}>
                  {title}
                </option>
              ))}
            </Select>
          )}
        </Field>
      )}
    </>
  )
}

const titleOf = (campaign: Campaign | undefined, id: string) =>
  campaign?.products.find((product) => product.id === id)?.title ?? 'สินค้าที่เลือกไว้'

function Images({ values, problems, options, onChange }: PartProps) {
  const { images } = options
  const isHidden = !!values.imageId && !images.some(({ id }) => id === values.imageId)
  return (
    <div className="space-y-2">
      {images.length > 0 ? (
        <Radios
          legend="ภาพ"
          value={values.imageId}
          error={problems.imageId}
          onChange={(imageId) => onChange('imageId', { ...values, imageId })}
          choices={images.map(({ id, alt }) => ({
            value: id,
            label: (
              <span className="flex items-center gap-3">
                <img
                  src={campaignImageUrl(id)}
                  alt=""
                  loading="lazy"
                  className="h-14 w-20 shrink-0 rounded-thumb border bg-ivory-cream object-cover"
                />
                {/* The banner has no description. */}
                <span className="min-w-0 wrap-anywhere">{alt || 'ภาพใหญ่ด้านบนของหน้าร้าน'}</span>
              </span>
            ),
          }))}
        />
      ) : (
        <>
          <p>
            หน้าร้านที่เผยแพร่แล้วยังไม่มีภาพ <PageLink to="/storefront">เพิ่มภาพและเผยแพร่หน้าร้านก่อน</PageLink>
          </p>
          {problems.imageId && <FieldError id="no-images">{problems.imageId}</FieldError>}
        </>
      )}
      {isHidden && <p className="text-status-wait">ลูกค้าไม่เห็นภาพที่เลือกไว้แล้ว เลือกภาพอื่น</p>}
      <p className="text-sm text-muted-foreground">
        ชื่อแบรนด์เป็นตัวอักษรสีเข้มบนภาพ ภาพที่ด้านบนสว่างและโล่งจะอ่านง่ายกว่า
      </p>
    </div>
  )
}

const Sharing = ({ count }: { count: number | undefined }) => (
  <div className="rounded-thumb bg-ivory-cream px-3 py-2">
    {/* Always present, so that screen readers announce a new number. */}
    <p role="status" className="font-medium">
      {count === undefined
        ? ''
        : count === 0
          ? 'ยังไม่มีแคมเปญของแบรนด์อื่นในช่วงนี้'
          : `มี ${count} แคมเปญของแบรนด์อื่นสลับแสดงในช่วงนี้`}
    </p>
    <p className="text-sm">แคมเปญในตำแหน่งเดียวกันสลับกันแสดง ไม่รับประกันจำนวนครั้งที่แสดง</p>
  </div>
)

const PageLink = ({ to, children }: { to: string; children: ReactNode }) => (
  <Link to={to} className="font-medium underline underline-offset-4">
    {children}
  </Link>
)

/** One of a few, where the choice itself has to be read. */
function Radios({
  legend,
  value,
  error,
  isRow = false,
  choices,
  onChange,
}: {
  legend: string
  value: string
  error?: string
  isRow?: boolean
  choices: { value: string; label: ReactNode; isDisabled?: boolean }[]
  onChange: (value: string) => void
}) {
  const name = useId()
  return (
    <fieldset className="min-w-0" aria-describedby={error ? `${name}-error` : undefined}>
      <legend className="mb-1 font-medium">{legend}</legend>
      <div className={isRow ? 'flex flex-wrap gap-x-6' : undefined}>
        {choices.map((choice) => (
          <label
            key={choice.value}
            className={`flex min-h-9 items-center gap-2.5 py-1 pointer-coarse:min-h-11 ${choice.isDisabled ? 'text-muted-foreground' : 'cursor-pointer'}`}
          >
            <input
              type="radio"
              name={name}
              value={choice.value}
              checked={choice.value === value}
              disabled={choice.isDisabled}
              aria-invalid={error ? true : undefined}
              className="size-4 shrink-0"
              onChange={() => onChange(choice.value)}
            />
            <span className="min-w-0">{choice.label}</span>
          </label>
        ))}
      </div>
      {error && <FieldError id={`${name}-error`}>{error}</FieldError>}
    </fieldset>
  )
}
