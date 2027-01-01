import type { ReactNode } from 'react'

// The colours of the drawings come from the tastes, as in DESIGN.md.
const removed = {
  fill: 'none',
  stroke: 'var(--color-taste-bold)',
  strokeWidth: 1,
  strokeDasharray: '2 5',
}
const Skin = () => <circle r="44" fill="var(--color-taste-bold)" />
const Fruit = ({ r }: { r: number }) => <circle r={r} fill="var(--color-taste-bright)" />

/** What is still around the bean while it dries. A dashed line is what was taken off. */
const processes: { code: string; name: string; text: string; layers: ReactNode }[] = [
  {
    code: 'washed',
    name: 'Washed',
    text: 'ล้างเนื้อผลไม้ออกก่อนตาก รสใสสะอาด เห็นความต่างของแหล่งปลูกชัด',
    layers: (
      <>
        <circle r="44" {...removed} />
        <circle r="30" {...removed} />
      </>
    ),
  },
  {
    code: 'honey',
    name: 'Honey',
    text: 'ปอกเปลือกแล้วเหลือเมือกหวานไว้ตอนตาก ได้ความหวานและเนื้อสัมผัสเพิ่ม',
    layers: (
      <>
        <circle r="44" {...removed} />
        <Fruit r={30} />
      </>
    ),
  },
  {
    code: 'natural',
    name: 'Natural',
    text: 'ตากทั้งผล เมล็ดอยู่กับเนื้อผลไม้จนแห้ง กลิ่นผลไม้สุกชัด หวานฉ่ำ',
    layers: (
      <>
        <Skin />
        <Fruit r={39} />
      </>
    ),
  },
  {
    code: 'anaerobic',
    name: 'Anaerobic',
    text: 'หมักในถังปิดไม่ให้อากาศเข้าก่อนตาก กลิ่นจัดและแปลกกว่าแบบอื่น',
    layers: (
      <>
        <rect x="-56" y="-56" width="112" height="112" rx="10" fill="#b9c7af" />
        <path d="M-22-62h44" stroke="#50352f" strokeWidth="5" />
        <Skin />
        <Fruit r={39} />
      </>
    ),
  },
]

export const ProcessGuide = () => (
  <section
    id="process"
    aria-labelledby="process-heading"
    className="scroll-mt-4 rounded-panel bg-card px-(--pad) py-[clamp(3.5rem,7vw,6.5rem)]"
  >
    <div className="grid items-end gap-x-12 gap-y-3 min-[60rem]:grid-cols-[7fr_5fr]">
      <h2 id="process-heading" className="text-headline">
        Process เปลี่ยนรสอย่างไร
      </h2>
      <p className="max-w-[34rem]">เมล็ดกาแฟคือเมล็ดของผลไม้ ส่วนที่เหลืออยู่รอบเมล็ดตอนตากคือสิ่งที่ทำให้รสต่างกัน</p>
    </div>
    <ul className="mt-10 divide-y divide-ivory-cream-floor border-t border-ivory-cream-floor">
      {processes.map(({ code, name, text, layers }) => (
        <li
          key={code}
          className="grid grid-cols-[6rem_minmax(0,1fr)] items-center gap-x-[1.4rem] gap-y-0.5 py-7 md:grid-cols-[8rem_12rem_minmax(0,1fr)_auto] md:gap-x-8"
        >
          <svg
            viewBox="-66 -66 132 132"
            aria-hidden="true"
            className="w-24 max-md:row-span-3 max-md:self-start md:w-32"
          >
            {layers}
            <circle r="24" fill="var(--color-page-ivory)" />
            <ellipse rx="13" ry="19" fill="var(--color-taste-smooth-fg)" />
            <path
              d="M1-18C-6-6 7 6-1 18"
              fill="none"
              stroke="var(--color-page-ivory)"
              strokeWidth="1.6"
            />
          </svg>
          <h3 className="text-[clamp(1.75rem,2.8vw,2.4rem)] leading-[1.4] font-medium">{name}</h3>
          <p className="max-w-[30rem]">{text}</p>
          <a
            href={`/products?category=coffee&process=${code}`}
            className="justify-self-start py-2 font-medium underline decoration-edge decoration-1 underline-offset-[0.3em] hover:decoration-current"
          >
            ดูกาแฟ {name}
          </a>
        </li>
      ))}
    </ul>
  </section>
)

const fixes = [
  ['เปรี้ยวแหลมไป', 'บดละเอียดขึ้น หรือใช้น้ำร้อนขึ้น'],
  ['ขมไป', 'บดหยาบขึ้น หรือใช้น้ำเย็นลง'],
  ['จางไป', 'เพิ่มกาแฟทีละ 1 กรัม'],
]

export const BrewGuide = () => (
  <section
    id="brew"
    aria-labelledby="brew-heading"
    className="grid scroll-mt-4 items-center min-[60rem]:grid-cols-[7fr_5fr]"
  >
    <img
      src="/home/pour-over.webp"
      alt="มือกำลังรินน้ำร้อนลงดริปเปอร์บนโต๊ะไม้สีอ่อน"
      loading="lazy"
      className="h-[105vw] w-full rounded-panel object-cover md:h-[34rem] min-[60rem]:order-last min-[60rem]:h-[clamp(36rem,62vw,56rem)]"
    />
    <div className="max-w-[46rem] px-(--pad) pt-11 pb-16 min-[60rem]:py-20">
      <h2 id="brew-heading" className="text-headline">
        เริ่มชงจากตรงนี้
      </h2>
      <p className="mt-4 text-[clamp(1.3rem,2.3vw,1.9rem)] leading-[1.65]">
        กาแฟ 15 กรัม น้ำ 240 กรัม ร้อน 92 องศา ใช้เวลาราว 3 นาที
      </p>
      <dl className="mt-8 divide-y border-t">
        {fixes.map(([problem, fix]) => (
          <div key={problem} className="grid grid-cols-[8rem_1fr] gap-4 py-3">
            <dt className="font-medium">{problem}</dt>
            <dd className="text-muted-foreground">{fix}</dd>
          </div>
        ))}
      </dl>
    </div>
  </section>
)
