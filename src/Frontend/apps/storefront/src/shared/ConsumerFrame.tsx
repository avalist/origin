import type { ReactNode } from 'react'

/** The frame of the pages about signing in and the account: a narrow column on a panel, and a photo beside it where there is room. */
export const ConsumerFrame = ({ title, children }: { title: string; children: ReactNode }) => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto grid w-full grid-cols-[minmax(0,1fr)] max-w-[120rem] gap-(--inset) px-(--inset) pb-[clamp(3rem,6vw,6rem)] outline-none min-[60rem]:grid-cols-[7fr_5fr]"
  >
    <div className="min-w-0 rounded-panel bg-card px-(--pad) py-[clamp(2.5rem,6vw,5.5rem)]">
      <div className="max-w-[28rem] space-y-6">
        <h1>{title}</h1>
        {children}
      </div>
    </div>
    <img
      src="/home/pour-over.webp"
      alt=""
      loading="lazy"
      className="hidden size-full max-h-[46rem] rounded-panel object-cover min-[60rem]:block"
    />
  </main>
)
