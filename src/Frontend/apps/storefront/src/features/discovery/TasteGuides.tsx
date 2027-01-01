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

interface Row {
  name: string
  text: string
  drawing: ReactNode
  link?: { href: string; label: string }
}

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

const coffeeRows: Row[] = processes.map(({ code, name, text, layers }) => ({
  name,
  text,
  link: { href: `/products?category=coffee&process=${code}`, label: `ดูกาแฟ ${name}` },
  drawing: (
    <>
      {layers}
      <circle r="24" fill="var(--color-page-ivory)" />
      <ellipse rx="13" ry="19" fill="var(--color-taste-smooth-fg)" />
      <path
        d="M1-18C-6-6 7 6-1 18"
        fill="none"
        stroke="var(--color-page-ivory)"
        strokeWidth="1.6"
      />
    </>
  ),
}))

const leafShape = 'M0 58C-44 26-40-28 0-60C40-28 44 26 0 58Z'

/** A leaf that browns from the edge inwards. `green` is how much of it is still green. */
const Leaf = ({ green }: { green: number }) => (
  <>
    <path d={leafShape} fill="var(--color-taste-bold)" />
    {green < 1 && <path d={leafShape} transform="scale(.86)" fill="var(--color-taste-bright)" />}
    {green > 0 && (
      <path d={leafShape} transform={`scale(${green})`} fill="var(--color-taste-smooth)" />
    )}
    <path
      d="M0 62V-44M0 24 20 6M0 24-20 6M0-4 18-20M0-4-18-20"
      fill="none"
      stroke="var(--color-page-ivory)"
      strokeWidth="1.6"
    />
  </>
)

const teaRows: Row[] = [
  {
    name: 'ชาเขียว',
    text: 'ให้ความร้อนทันทีหลังเก็บ ใบจึงยังเขียว รสสด มีกลิ่นถั่วหรือสาหร่าย',
    drawing: <Leaf green={1} />,
  },
  {
    name: 'อู่หลง',
    text: 'ปล่อยให้ขอบใบทำปฏิกิริยากับอากาศบางส่วน หอมดอกไม้ เนื้อนุ่มกว่าชาเขียว',
    drawing: <Leaf green={0.62} />,
  },
  {
    name: 'ชาดำ',
    text: 'ทำปฏิกิริยากับอากาศเต็มที่ก่อนอบแห้ง สีเข้ม หวานแบบน้ำผึ้งหรือผลไม้แห้ง',
    drawing: <Leaf green={0} />,
  },
  {
    name: 'มัทฉะ',
    text: 'คลุมร่มก่อนเก็บ แล้วบดทั้งใบเป็นผง เราจึงดื่มใบชาทั้งใบ รสเข้มและมีความนัว',
    drawing: (
      <>
        <path d="M-54-4H54C54 36 30 54 0 54S-54 36-54-4Z" fill="var(--color-taste-bold)" />
        <ellipse cy="-4" rx="54" ry="18" fill="var(--color-taste-smooth)" />
        <ellipse cx="-8" cy="-6" rx="26" ry="7" fill="var(--color-taste-smooth-bg)" />
      </>
    ),
    link: { href: '/products?category=matcha', label: 'ดูมัทฉะ' },
  },
]

/** Ten pieces of a bar. The dark ones are cocoa. */
const Bar = ({ cocoa }: { cocoa: number }) =>
  Array.from({ length: 10 }, (_, index) => (
    <rect
      key={index}
      x={index % 2 ? 2 : -38}
      y={-58 + Math.floor(index / 2) * 24}
      width="36"
      height="20"
      rx="3"
      fill={index < 10 - cocoa ? 'var(--color-taste-bright)' : 'var(--color-taste-bold)'}
    />
  ))

const cocoaRows: Row[] = [
  {
    name: '50%',
    text: 'โกโก้ครึ่งหนึ่ง ที่เหลือส่วนใหญ่คือน้ำตาล หวานนำ กินง่าย เริ่มจากตรงนี้ได้',
    drawing: <Bar cocoa={5} />,
  },
  {
    name: '70%',
    text: 'หวานกับขมพอกัน เริ่มแยกออกว่าโกโก้แต่ละสวนเปรี้ยวแบบผลไม้ หรือหอมแบบถั่ว',
    drawing: <Bar cocoa={7} />,
  },
  {
    name: '100%',
    text: 'ไม่มีน้ำตาล ขมเต็มคำ ใช้ทำโกโก้ร้อนแล้วเติมความหวานเองก็ได้',
    drawing: <Bar cocoa={10} />,
  },
]

const guides = [
  {
    id: 'coffee',
    name: 'กาแฟ',
    text: 'เมล็ดกาแฟคือเมล็ดของผลไม้ ส่วนที่เหลืออยู่รอบเมล็ดตอนตากคือสิ่งที่ทำให้รสต่างกัน',
    rows: coffeeRows,
    link: { href: '/products?category=coffee', label: 'ดูกาแฟทั้งหมด' },
  },
  {
    id: 'tea',
    name: 'ชา',
    text: 'ชาทุกแบบมาจากต้นเดียวกัน ต่างกันที่ปล่อยให้ใบทำปฏิกิริยากับอากาศนานแค่ไหน',
    rows: teaRows,
    link: { href: '/products?category=tea', label: 'ดูชาทั้งหมด' },
  },
  {
    id: 'cocoa',
    name: 'โกโก้',
    text: 'ตัวเลขบนห่อบอกว่ามีโกโก้อยู่เท่าไร ยิ่งมาก น้ำตาลยิ่งน้อย แต่ไม่ได้แปลว่าขมเท่ากันทุกแบรนด์',
    rows: cocoaRows,
    link: { href: '/products?category=craft_chocolate', label: 'ดูคราฟต์ช็อกโกแลตทั้งหมด' },
  },
]

const linkClass =
  'justify-self-start py-2 font-medium underline decoration-edge decoration-1 underline-offset-[0.3em] hover:decoration-current'

/** Where the taste of each kind comes from. Radio buttons and CSS choose the kind, so it needs no JavaScript. */
export const TasteGuide = () => (
  <section
    id="process"
    aria-labelledby="process-heading"
    className="guide scroll-mt-4 rounded-panel bg-card px-(--pad) py-[clamp(2.5rem,5vw,4.5rem)]"
  >
    <h2 id="process-heading" className="text-headline">
      รสมาจากไหน
    </h2>
    <fieldset className="mt-5 flex flex-wrap gap-2">
      <legend className="sr-only">เลือกเครื่องดื่ม</legend>
      {guides.map(({ id, name }) => (
        <label key={id} className="guide-choice">
          <input
            type="radio"
            name="guide"
            value={id}
            defaultChecked={id === 'coffee'}
            className="sr-only"
          />
          {name}
        </label>
      ))}
    </fieldset>
    {guides.map(({ id, text, rows, link }) => (
      <div key={id} data-guide={id} className="guide-panel">
        <p className="mt-6 max-w-[36rem]">{text}</p>
        <ul className="mt-6 divide-y divide-ivory-cream-floor border-y border-ivory-cream-floor">
          {rows.map((row) => (
            <li
              key={row.name}
              className="grid grid-cols-[4.5rem_minmax(0,1fr)] items-center gap-x-5 gap-y-0.5 py-4 md:grid-cols-[6rem_12rem_minmax(0,1fr)_auto] md:gap-x-8"
            >
              <svg
                viewBox="-66 -66 132 132"
                aria-hidden="true"
                className="w-18 max-md:row-span-3 max-md:self-start md:w-24"
              >
                {row.drawing}
              </svg>
              <h3 className="text-[clamp(1.5rem,2.4vw,2.1rem)] leading-[1.4] font-medium">
                {row.name}
              </h3>
              <p className="max-w-[30rem]">{row.text}</p>
              {row.link && (
                <a href={row.link.href} className={linkClass}>
                  {row.link.label}
                </a>
              )}
            </li>
          ))}
        </ul>
        <a href={link.href} className={`mt-6 inline-block ${linkClass}`}>
          {link.label}
        </a>
      </div>
    ))}
  </section>
)

const recipes: [name: string, amount: string, how: string][] = [
  ['กาแฟดริป', '15 กรัม ต่อน้ำ 240 กรัม', '92 องศา ราว 3 นาที'],
  ['ชาเขียว', '3 กรัม ต่อน้ำ 180 กรัม', '75 องศา ราว 2 นาที'],
  ['มัทฉะ', '2 กรัม ต่อน้ำ 60 กรัม', '75 องศา ตีจนขึ้นฟอง'],
  ['โกโก้ร้อน', '20 กรัม ต่อนม 200 กรัม', 'อุ่นไฟอ่อน คนจนเนียน ไม่ต้องเดือด'],
]

export const BrewGuide = () => (
  <section
    id="brew"
    aria-labelledby="brew-heading"
    className="grid scroll-mt-4 items-stretch gap-y-10 min-[60rem]:grid-cols-[7fr_5fr]"
  >
    <div className="max-w-[50rem] self-center px-(--pad) min-[60rem]:py-6">
      <h2 id="brew-heading" className="text-headline">
        เริ่มชงจากตรงนี้
      </h2>
      <dl className="mt-8 divide-y border-y">
        {recipes.map(([name, amount, how]) => (
          <div
            key={name}
            className="grid gap-x-6 py-4 md:grid-cols-[9rem_1fr] md:items-baseline md:py-5"
          >
            <dt className="text-title">{name}</dt>
            <dd>
              <span className="font-medium">{amount}</span>{' '}
              <span className="block text-muted-foreground">{how}</span>
            </dd>
          </div>
        ))}
      </dl>
      <p className="mt-6 max-w-[34rem]">
        เปรี้ยวแหลมไป บดละเอียดขึ้น ขมหรือฝาดไป ลดเวลาหรือใช้น้ำเย็นลง จางไป เพิ่มทีละ 1 กรัม ปรับทีละอย่างแล้วชิมใหม่
      </p>
    </div>
    <div className="grid h-[46vw] grid-cols-2 gap-(--inset) md:h-[22rem] min-[60rem]:h-auto">
      <img
        src="/home/pour-over.webp"
        alt="มือกำลังรินน้ำร้อนลงดริปเปอร์บนโต๊ะไม้สีอ่อน"
        loading="lazy"
        className="h-full min-h-0 w-full rounded-panel object-cover min-[60rem]:h-0 min-[60rem]:min-h-full"
      />
      <img
        src="/home/tea-pour.webp"
        alt="มือกำลังรินชาจากกาสีขาวลงแก้วดินเผา"
        loading="lazy"
        className="h-full min-h-0 w-full rounded-panel object-cover object-[70%_60%] min-[60rem]:h-0 min-[60rem]:min-h-full"
      />
    </div>
  </section>
)
