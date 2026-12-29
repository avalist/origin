import type { ReactNode } from 'react'

/** Labelled values, for reading. */
export const Facts = ({ items }: { items: [label: string, value: ReactNode][] }) => (
  <dl className="grid gap-x-4 gap-y-2 px-4 pt-1 pb-4 sm:grid-cols-[9rem_minmax(0,1fr)]">
    {items.map(([label, value]) => (
      <div key={label} className="sm:contents">
        <dt className="text-muted-foreground">{label}</dt>
        <dd className="min-w-0 wrap-anywhere">{value}</dd>
      </div>
    ))}
  </dl>
)

/** The end of a form. It stays in view while a long form is scrolled. */
export const FormActions = ({ note, children }: { note: string; children: ReactNode }) => (
  <div className="sticky bottom-0 flex flex-wrap items-center gap-2 border-t bg-background px-4 py-2.5">
    <p className="mr-auto text-sm text-muted-foreground">{note}</p>
    {children}
  </div>
)

/** The way to each part of a long page, and which one still holds something unsaved. */
export const SectionNav = ({
  parts,
}: {
  parts: { id: string; name: string; summary: string; isUnsaved?: boolean }[]
}) => (
  <nav aria-label="หมวดในหน้านี้" className="xl:sticky xl:top-5">
    <ul className="flex flex-wrap gap-1 xl:flex-col">
      {parts.map((part) => (
        <li key={part.id}>
          <a
            href={`#${part.id}`}
            className="flex min-h-9 flex-col justify-center rounded-thumb px-3 py-1.5 hover:bg-foreground/5 pointer-coarse:min-h-11"
          >
            <span className="font-medium">{part.name}</span>
            <span
              className={`text-sm max-xl:hidden ${part.isUnsaved ? 'font-medium text-status-wait' : 'text-muted-foreground'}`}
            >
              {part.isUnsaved ? 'ยังไม่ได้บันทึก' : part.summary}
            </span>
          </a>
        </li>
      ))}
    </ul>
  </nav>
)
