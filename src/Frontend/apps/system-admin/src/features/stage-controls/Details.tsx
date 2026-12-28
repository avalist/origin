/** Labelled values. An empty one is left out. */
export function Details({ items }: { items: [label: string, value: string | null | undefined][] }) {
  return (
    <dl className="grid gap-x-4 gap-y-1 sm:grid-cols-[minmax(0,9.5rem)_minmax(0,1fr)]">
      {items.map(
        ([label, value]) =>
          value && (
            <div key={label} className="sm:contents">
              <dt className="text-muted-foreground">{label}</dt>
              <dd className="break-words">{value}</dd>
            </div>
          ),
      )}
    </dl>
  )
}
