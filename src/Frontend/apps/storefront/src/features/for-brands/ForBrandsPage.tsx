import { buttonVariants } from '@origin/ui'
import type { ReactNode } from 'react'
import { Pack } from '../../shared/Pack'
import { Sponsored } from '../../shared/Sponsored'

/** Drawn packs of made-up products. They only show what a place looks like, so they have no link. */
const packs = {
  coffee: { src: '/samples/nam-khuen.webp' },
  monday: { src: '/samples/chet-wan-wan-chan.webp' },
  friday: { src: '/samples/chet-wan-wan-suk.webp' },
  greenTea: { src: '/samples/yod-on.webp', scale: 0.7 },
  blackTea: { src: '/samples/dok-pip.webp', scale: 0.7 },
  matcha: { src: '/samples/chao-raek.webp', scale: 0.47 },
  chocolate: { src: '/samples/khlong-loi.webp', scale: 0.78 },
}

const campaigns: {
  name: string
  text: string
  facts: [label: string, value: string][]
  place: ReactNode
}[] = [
  {
    name: 'Product Launch',
    text: 'เปิดตัวสินค้าใหม่บนเวทีแรกที่คนเห็นเมื่อเข้าเว็บ สินค้ายืนบนวันที่เปิดตัว และอยู่ต่อจนครบสัปดาห์',
    facts: [
      ['ระยะเวลา', '7 วัน'],
      ['อยู่ตรงไหน', 'เวทีบนสุดของหน้าแรก'],
      ['เหมาะกับ', 'สินค้าใหม่ ล็อตใหม่ หรือรสใหม่'],
    ],
    place: (
      <div data-taste="fresh" className="taste-plate place place-week">
        {[1, 2, 3, 4, 5, 6, 7].map((day) => (
          <span key={day} className="relative text-[1.125rem] font-medium">
            {day === 3 && (
              <span className="absolute bottom-[12%] left-1/2 flex w-max -translate-x-1/2">
                <Pack {...packs.greenTea} />
              </span>
            )}
            <span className="relative">{day}</span>
          </span>
        ))}
      </div>
    ),
  },
  {
    name: 'Featured Product',
    text: 'วางสินค้าของคุณข้างรสที่คนกำลังเลือกอยู่ คนที่เลือกหอมหวานจะเห็นสินค้าหอมหวาน ไม่ใช่โฆษณาที่ไม่เกี่ยวกัน',
    facts: [
      ['ระยะเวลา', 'ตกลงช่วงวันก่อนเริ่ม'],
      ['อยู่ตรงไหน', 'พื้นที่สปอนเซอร์ใต้รสที่ตรงกับสินค้า'],
      ['เหมาะกับ', 'สินค้าที่ขายอยู่แล้วและอยากให้คนเห็นมากขึ้น'],
    ],
    place: (
      <div data-taste="sweet" className="taste-plate place items-center! text-(--word)">
        <span className="text-[clamp(1.75rem,4vw,3.5rem)] leading-[1.3] font-medium">หอมหวาน</span>
        <span className="self-end">
          <Pack {...packs.blackTea} />
        </span>
      </div>
    ),
  },
  {
    name: 'Brand Spotlight',
    text: 'เล่าว่าคุณเป็นใคร ทำงานอย่างไร พร้อมกลุ่มสินค้าของแบรนด์ ในพื้นที่ใหญ่ที่มีแบรนด์เดียว',
    facts: [
      ['ระยะเวลา', 'ตกลงช่วงวันก่อนเริ่ม'],
      ['อยู่ตรงไหน', 'หน้าคู่กลางหน้าแรก ใช้ภาพงานจริงของคุณ'],
      ['เหมาะกับ', 'แบรนด์ที่มีเรื่องเล่ามากกว่าสินค้าตัวเดียว'],
    ],
    place: (
      <div className="place relative bg-[url(/home/tea-leaf.webp)] bg-cover bg-[50%_30%] justify-end!">
        <span className="absolute top-[8%] left-[6%] text-[clamp(1.75rem,4vw,3.5rem)] leading-[1.3] font-medium text-taste-smooth-fg">
          ใบที่สาม
        </span>
        <Pack {...packs.greenTea} />
        <Pack {...packs.blackTea} />
      </div>
    ),
  },
  {
    name: 'Seasonal Collection',
    text: 'เข้าร่วมคอลเลกชันตามเทศกาลกับแบรนด์อื่น ในช่วงที่คนกำลังหาของขวัญหรือของประจำฤดู',
    facts: [
      ['ระยะเวลา', 'ตามช่วงของเทศกาล'],
      ['อยู่ตรงไหน', 'ฉากรวมของเทศกาลบนหน้าแรก'],
      ['เหมาะกับ', 'กล่องของขวัญและสินค้าที่ทำเฉพาะช่วง'],
    ],
    place: (
      <div className="place bg-[linear-gradient(to_top,#2c5240_22%,var(--color-origin-green)_calc(22%+0.5px))]">
        <Pack {...packs.friday} />
        <Pack {...packs.blackTea} />
        <Pack {...packs.chocolate} />
        <Pack {...packs.matcha} />
      </div>
    ),
  },
]

const steps = [
  ['ส่งคำขอ', 'เลือกแบบแคมเปญ สินค้า และช่วงวันที่อยากได้'],
  ['ทีมงานตรวจ', 'ดูข้อความ ภาพ และคำกล่าวอ้าง ถ้าต้องแก้ เราบอกว่าแก้ตรงไหน'],
  ['จองพื้นที่', 'แต่ละช่วงมีที่จำกัด ยืนยันแล้วจึงเป็นของคุณ เราไม่รับเกินจำนวน'],
  ['ขึ้นหน้าเว็บ', 'เริ่มและจบตามวันที่ตกลง พร้อมป้ายสปอนเซอร์'],
  ['ดูผล', 'รายงานบอกว่าแคมเปญแสดงไปเท่าไร และมีคนกดออกไปหาคุณกี่ครั้ง'],
]

/** What a brand gets here. It names no price and promises no result, because neither is decided. */
export const ForBrandsPage = () => (
  <main
    id="content"
    tabIndex={-1}
    className="mx-auto max-w-[120rem] space-y-[clamp(5rem,10vw,9rem)] px-(--inset) pb-[clamp(5rem,10vw,9rem)] outline-none"
  >
    <section className="offer">
      <div>
        <h1>เว้นที่ตรงนี้ไว้ให้แบรนด์ของคุณ</h1>
        <p className="mt-4 max-w-[38rem] text-[clamp(1.0625rem,1.5vw,1.3rem)]">
          ให้คนที่รักกาแฟ ชา มัทฉะ และช็อกโกแลต ได้เจอแบรนด์ที่เขายังไม่รู้จัก แล้วไปซื้อกับคุณโดยตรง
        </p>
        <div className="mt-6 flex flex-wrap gap-3">
          <a href="#campaigns" className={buttonVariants()}>
            ดูแคมเปญทั้งสี่แบบ
          </a>
          <a href="/" className={buttonVariants({ variant: 'quiet' })}>
            ดูพื้นที่บนหน้าแรก
          </a>
        </div>
      </div>
      <div className="offer-row">
        <Pack {...packs.coffee} isEager />
        <Pack {...packs.greenTea} isEager />
        <p className="offer-empty">
          แบรนด์
          <br />
          ของคุณ
        </p>
        <Pack {...packs.chocolate} isEager />
        <Pack {...packs.matcha} isEager />
        <Pack {...packs.monday} isEager />
      </div>
    </section>

    <section
      aria-labelledby="why-heading"
      className="grid items-center gap-y-10 min-[60rem]:grid-cols-[5fr_7fr]"
    >
      <img
        src="/home/cacao.webp"
        alt="มือถือฝักโกโก้ที่ผ่าแล้ว เห็นเมล็ดหุ้มเนื้อสีขาว"
        loading="lazy"
        className="h-[clamp(20rem,48vw,42rem)] w-full rounded-panel object-cover object-[45%_50%]"
      />
      <div className="px-(--pad) min-[60rem]:pl-[clamp(2.5rem,6vw,6rem)]">
        <h2 id="why-heading" className="max-w-[14em] text-headline">
          คุณซื้อการมองเห็น ไม่ใช่ระบบร้านค้าอีกระบบ
        </h2>
        <dl className="mt-8 divide-y border-y">
          {[
            ['ลูกค้ายังเป็นของคุณ', 'เราพาคนไปที่ช่องทางเดิมของคุณ การสั่งซื้อและการส่งเกิดขึ้นที่นั่น'],
            ['ไม่หักจากยอดขาย', 'ไม่มีค่าคอมมิชชัน ขายได้เท่าไรเป็นของคุณ'],
            ['รู้ค่าใช้จ่ายก่อนเริ่ม', 'คิดเป็นแพ็กเกจต่อแคมเปญ ไม่มีการประมูลแข่งกัน'],
          ].map(([name, text]) => (
            <div key={name} className="py-5">
              <dt className="text-title">{name}</dt>
              <dd className="mt-1">{text}</dd>
            </div>
          ))}
        </dl>
      </div>
    </section>

    <section id="campaigns" aria-labelledby="campaigns-heading" className="scroll-mt-6">
      <div className="px-(--pad)">
        <h2 id="campaigns-heading" className="text-headline">
          สี่แบบของการถูกค้นพบ
        </h2>
        <p className="mt-3 max-w-[36rem]">
          ทุกพื้นที่มีป้าย <Sponsored className="mx-0.5" /> แยกจากรายการปกติ และไม่เปลี่ยนลำดับสินค้าของใคร
        </p>
      </div>
      <ul className="mt-[clamp(2rem,4vw,4rem)] space-y-[clamp(3rem,6vw,6rem)]">
        {campaigns.map(({ name, text, facts, place }) => (
          <li
            key={name}
            className="grid items-center gap-x-[clamp(2rem,5vw,5rem)] gap-y-6 pl-(--pad) max-[60rem]:pr-(--pad) min-[60rem]:grid-cols-[5fr_7fr]"
          >
            <div>
              <h3 className="text-[clamp(1.75rem,3vw,2.6rem)] leading-[1.3] font-medium">{name}</h3>
              <p className="mt-3 max-w-[30rem]">{text}</p>
              <dl className="mt-5 space-y-1.5">
                {facts.map(([label, value]) => (
                  <div key={label} className="grid grid-cols-[6.5rem_1fr] gap-3">
                    <dt className="text-muted-foreground">{label}</dt>
                    <dd className="font-medium">{value}</dd>
                  </div>
                ))}
              </dl>
            </div>
            <div aria-hidden="true">{place}</div>
          </li>
        ))}
      </ul>
    </section>

    <section
      aria-labelledby="steps-heading"
      className="rounded-panel bg-card px-(--pad) py-[clamp(3.5rem,7vw,6.5rem)]"
    >
      <h2 id="steps-heading" className="text-headline">
        จากคำขอถึงรายงาน
      </h2>
      <ol className="mt-8 divide-y divide-ivory-cream-floor border-y border-ivory-cream-floor">
        {steps.map(([name, text]) => (
          <li key={name} className="grid gap-x-10 gap-y-1 py-5 md:grid-cols-[16rem_1fr]">
            <h3 className="text-title">{name}</h3>
            <p className="max-w-[36rem]">{text}</p>
          </li>
        ))}
      </ol>
      <p className="mt-8 max-w-[40rem]">
        <strong className="font-semibold">สิ่งที่เราไม่สัญญา</strong> เราไม่รับประกันจำนวนคนเห็น จำนวนคลิก
        หรือยอดขาย เราสัญญาเรื่องพื้นที่และช่วงเวลาที่ยืนยันแล้วเท่านั้น
      </p>
    </section>

    <section aria-labelledby="now-heading" className="px-(--pad)">
      <h2 id="now-heading" className="max-w-[16em] text-headline">
        ตอนนี้เปิดเฉพาะแบรนด์ที่ได้รับเชิญ
      </h2>
      <p className="mt-4 max-w-[38rem]">
        เรากำลังเตรียมช่วงทดลองกับแบรนด์กลุ่มแรกจากทั้งสี่หมวด ราคาสมาชิกและแพ็กเกจแคมเปญยังไม่ประกาศ
        ตัวอย่างบนหน้าแรกแสดงให้เห็นว่าแต่ละพื้นที่จะเป็นอย่างไร
      </p>
      <a href="/" className={buttonVariants({ className: 'mt-7' })}>
        ดูตัวอย่างบนหน้าแรก
      </a>
    </section>
  </main>
)
