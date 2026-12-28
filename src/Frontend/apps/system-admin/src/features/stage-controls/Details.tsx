/** Labelled values. An empty one is left out. */
export function Details({ items }: { items: [label: string, value: string | null | undefined][] }) {
  return (
    <dl className="grid gap-x-6 gap-y-2 sm:grid-cols-[minmax(0,13rem)_minmax(0,1fr)]">
      {items.map(
        ([label, value]) =>
          value && (
            <div key={label} className="sm:contents">
              <dt className="text-muted-foreground">{label}</dt>
              <dd>{value}</dd>
            </div>
          ),
      )}
    </dl>
  )
}
