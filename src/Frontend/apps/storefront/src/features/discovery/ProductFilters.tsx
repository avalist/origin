import type { components } from '@origin/api-client'
import { Button, Field, Input, Select } from '@origin/ui'
import { attributeName } from '../../shared/attribute-name'
import type { ProductQuery } from './product-query'

type Filter = components['schemas']['ProductFilter']

/** The controls of one form stand in several places of the page and name it. */
const form = 'product-filters'

const names: Record<string, string> = {
  category: 'หมวด',
  brand: 'ร้าน',
  available: 'สถานะขาย',
  tag: 'แท็กกลิ่นรส',
  format: 'รูปแบบ',
}
/** Parameters are written like `intendedUse`, and attributes like `intended_use`. */
const nameOf = (field: string) =>
  names[field] ?? attributeName(field.replace(/[A-Z]/g, (letter) => `_${letter.toLowerCase()}`))

/**
 * Everything to narrow the list by, except tastes. Below 60rem it is closed and says how many are chosen. From there
 * on it is always open, in browsers that allow it.
 *
 * @param kept Choices that have no control here and are sent along.
 */
export function ProductFilters({
  query,
  filters,
  kept,
  unusable,
}: {
  query: ProductQuery
  filters: readonly Filter[]
  kept: readonly [name: string, value: string][]
  unusable: readonly string[]
}) {
  const groups = filters.filter(({ field }) => field !== 'taste' && nameOf(field))
  const isGeneral = ({ field }: Filter) => ['category', 'brand', 'available'].includes(field)
  const chosenCount =
    groups.flatMap(({ options }) => options).filter(({ chosen }) => chosen).length +
    (query.minPrice || query.maxPrice ? 1 : 0)
  const isSearchUnusable = unusable.includes('q')
  return (
    <details className="filters" open={unusable.length > 0}>
      <summary className="flex min-h-12 cursor-pointer items-center rounded-pill border border-input px-5 font-medium">
        ตัวกรอง{chosenCount > 0 && ` (เลือกอยู่ ${chosenCount})`}
        <svg
          viewBox="0 0 24 24"
          aria-hidden="true"
          className="ml-auto size-5 fill-none stroke-current stroke-[1.75] in-open:rotate-180"
        >
          <path d="m6 9 6 6 6-6" />
        </svg>
      </summary>
      {/* The browser must not put back choices that the address does not have. */}
      <form
        id={form}
        action="/products"
        autoComplete="off"
        className="space-y-7 pt-5 min-[60rem]:pt-0"
      >
        {isSearchUnusable ? (
          <Field label="คำค้น">
            {(control) => (
              <Input {...control} type="search" name="q" defaultValue={query.q} aria-invalid />
            )}
          </Field>
        ) : (
          query.q && <input type="hidden" name="q" value={query.q} />
        )}
        {kept.map(([name, value]) => (
          <input key={`${name} ${value}`} type="hidden" name={name} value={value} />
        ))}
        {groups.filter(isGeneral).map((filter) => (
          <Options key={filter.field} filter={filter} />
        ))}
        <fieldset>
          <legend className="font-semibold">ราคา (บาท)</legend>
          <div className="mt-2 flex items-center gap-2">
            <PriceInput
              name="minPrice"
              label="ราคาต่ำสุด"
              value={query.minPrice}
              isInvalid={unusable.includes('minPrice')}
            />
            <span aria-hidden="true">–</span>
            <PriceInput
              name="maxPrice"
              label="ราคาสูงสุด"
              value={query.maxPrice}
              isInvalid={unusable.includes('maxPrice')}
            />
          </div>
        </fieldset>
        {groups
          .filter((filter) => !isGeneral(filter))
          .map((filter) => (
            <Options key={filter.field} filter={filter} />
          ))}
        <div className="sticky bottom-0 bg-background py-3">
          <Button type="submit" className="w-full">
            ดูผล
          </Button>
        </div>
      </form>
    </details>
  )
}

/** One category at a time, and any number of everything else. */
function Options({ filter: { field, options } }: { filter: Filter }) {
  const isSingle = field === 'category'
  return (
    <fieldset className="min-w-0">
      <legend className="font-semibold">{nameOf(field)}</legend>
      <div className="mt-1 max-h-[19rem] overflow-y-auto pl-1">
        {isSingle && (
          <Option type="radio" name={field} value="" isChosen={!options.some((o) => o.chosen)}>
            ทุกหมวด
          </Option>
        )}
        {options.map(({ value, label, count, chosen }) => (
          <Option
            key={value}
            type={isSingle ? 'radio' : 'checkbox'}
            name={field}
            value={value}
            isChosen={chosen}
          >
            {label} <span className="text-muted-foreground">({count.toLocaleString('en-US')})</span>
          </Option>
        ))}
      </div>
    </fieldset>
  )
}

const Option = ({
  isChosen,
  children,
  ...input
}: {
  type: 'radio' | 'checkbox'
  name: string
  value: string
  isChosen: boolean
  children: React.ReactNode
}) => (
  <label className="flex min-h-11 items-center gap-3">
    <input
      {...input}
      defaultChecked={isChosen}
      className="size-5 shrink-0 accent-primary focus-visible:outline-offset-2"
    />
    <span className="min-w-0">{children}</span>
  </label>
)

const PriceInput = ({
  name,
  label,
  value,
  isInvalid,
}: {
  name: string
  label: string
  value?: string
  isInvalid: boolean
}) => (
  <Input
    name={name}
    aria-label={label}
    placeholder={name === 'minPrice' ? 'ต่ำสุด' : 'สูงสุด'}
    inputMode="numeric"
    defaultValue={value}
    aria-invalid={isInvalid || undefined}
    aria-describedby={isInvalid ? unusableId : undefined}
    className="min-w-0 px-4"
  />
)

/** The message about what cannot be used. */
export const unusableId = 'unusable'

/**
 * The tastes as large choices, each in its own colours.
 *
 * @param allHref The same list without a chosen taste.
 */
export const TasteChoices = ({
  filter: { options },
  allHref,
}: {
  filter: Filter
  allHref: string
}) => (
  <fieldset className="min-w-0">
    <legend className="sr-only">รส</legend>
    <div className="flex flex-wrap items-center gap-2">
      <a
        href={allHref}
        aria-current={options.some(({ chosen }) => chosen) ? undefined : 'true'}
        className="inline-flex min-h-12 items-center rounded-pill border border-input px-[1.15rem] hover:border-foreground aria-[current]:border-foreground aria-[current]:bg-foreground aria-[current]:text-background"
      >
        ทุกรส
      </a>
      {options.map(({ value, label, count, chosen }) => (
        <label key={value} data-taste={value} className="taste-choice">
          <input
            form={form}
            type="checkbox"
            name="taste"
            value={value}
            defaultChecked={chosen}
            className="sr-only"
          />
          <span aria-hidden="true" className="taste-dot" />
          {label} <span>({count.toLocaleString('en-US')})</span>
        </label>
      ))}
      <Button form={form} type="submit" variant="quiet">
        เลือกรส
      </Button>
    </div>
  </fieldset>
)

export const SortChoice = ({ query: { q, sort } }: { query: ProductQuery }) => (
  <div className="flex flex-wrap items-center gap-2">
    <label htmlFor="sort">เรียง</label>
    <Select
      id="sort"
      form={form}
      name="sort"
      autoComplete="off"
      defaultValue={sort === 'newest' || sort === 'price' ? sort : ''}
      className="w-44"
    >
      <option value="">{q ? 'ตรงที่สุด' : 'สลับร้าน'}</option>
      <option value="newest">มาใหม่</option>
      <option value="price">ราคาต่ำไปสูง</option>
    </Select>
    <Button form={form} type="submit" variant="quiet">
      เรียงใหม่
    </Button>
  </div>
)
