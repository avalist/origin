import type { components } from '@origin/api-client'
import { Button, Field, Input } from '@origin/ui'
import { attributeName } from '../../shared/attribute-name'
import { productsAddress, type ProductQuery } from './product-query'

type Filter = components['schemas']['ProductFilter']

const names: Record<string, string> = {
  taste: 'รส',
  category: 'หมวด',
  brand: 'ร้าน',
  available: 'สถานะขาย',
  tag: 'แท็กกลิ่นรส',
  format: 'รูปแบบ',
}
/** Parameters are written like `intendedUse`, and attributes like `intended_use`. */
export const nameOf = (field: string) =>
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
      <summary className="flex min-h-12 w-fit cursor-pointer items-center rounded-pill border border-input px-5 font-medium">
        ตัวกรอง
        {chosenCount > 0 && (
          <span>
            &nbsp;(<span className="sr-only">เลือกอยู่ </span>
            {chosenCount})
          </span>
        )}
        <svg
          viewBox="0 0 24 24"
          aria-hidden="true"
          className="ml-2 size-5 fill-none stroke-current stroke-[1.75] in-open:rotate-180"
        >
          <path d="m6 9 6 6 6-6" />
        </svg>
      </summary>
      {/* The browser must not put back choices that the address does not have. */}
      <form action="/products" autoComplete="off" className="space-y-7 pt-5 min-[60rem]:pt-0">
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

const X = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true" className="size-4 fill-none stroke-current stroke-2">
    <path d="m6 6 12 12M18 6 6 18" />
  </svg>
)

/**
 * The tastes as large choices, each in its own colours. Each is a link that adds the taste or takes it away, so one
 * press is enough, also without JavaScript. Phones show them in one row, without the link to every taste.
 */
export function TasteChoices({
  query,
  filter: { options },
}: {
  query: ProductQuery
  filter: Filter
}) {
  const chosenTastes = query.taste ?? []
  return (
    <ul
      aria-label="รส"
      className="grid auto-cols-[minmax(max-content,1fr)] grid-flow-col gap-1.5 md:flex md:flex-wrap md:gap-2"
    >
      <li className="max-md:hidden">
        <a
          href={productsAddress({ ...query, taste: undefined })}
          aria-current={chosenTastes.length > 0 ? undefined : 'true'}
          className="inline-flex min-h-12 items-center rounded-pill border border-input px-[1.15rem] hover:border-foreground aria-[current]:border-foreground aria-[current]:bg-foreground aria-[current]:text-background"
        >
          ทุกรส
        </a>
      </li>
      {options.map(({ value, label, count, chosen }) => (
        <li key={value} className="max-md:max-w-48">
          <a
            href={productsAddress({
              ...query,
              taste: chosen
                ? chosenTastes.filter((taste) => taste !== value)
                : [...chosenTastes, value],
            })}
            aria-current={chosen ? 'true' : undefined}
            data-taste={value}
            className="taste-choice"
          >
            {chosen ? <X /> : <span aria-hidden="true" className="taste-dot" />}
            {chosen && <span className="sr-only">เอาออก</span>}
            {label} <span className="max-md:hidden">({count.toLocaleString('en-US')})</span>
          </a>
        </li>
      ))}
    </ul>
  )
}

/** Links, so that one press sorts the list, also without JavaScript. */
export const SortChoice = ({ query }: { query: ProductQuery }) => (
  <div className="flex items-center gap-x-[clamp(0.75rem,4vw,1.25rem)]">
    <span id="sort" className="text-muted-foreground">
      เรียง
    </span>
    <ul aria-labelledby="sort" className="flex flex-wrap gap-x-[clamp(0.75rem,4vw,1.25rem)]">
      {[
        { sort: undefined, name: query.q ? 'ตรงที่สุด' : 'สลับร้าน' },
        { sort: 'newest', name: 'มาใหม่' },
        { sort: 'price', name: 'ราคาต่ำไปสูง' },
      ].map(({ sort, name }) => (
        <li key={name}>
          <a
            href={productsAddress({ ...query, sort })}
            aria-current={query.sort === sort ? 'true' : undefined}
            className="inline-flex min-h-11 items-center whitespace-nowrap decoration-1 underline-offset-[0.45em] hover:underline aria-[current]:font-medium aria-[current]:underline"
          >
            {name}
          </a>
        </li>
      ))}
    </ul>
  </div>
)
