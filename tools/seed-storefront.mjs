import { execFileSync } from 'node:child_process'
import { createHash, randomBytes } from 'node:crypto'
import { existsSync, mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'
import { tmpdir } from 'node:os'
import { basename, join } from 'node:path'
import { identities } from './seed-shops.mjs'
import { shops } from './shops.mjs'

const sharp = createRequire(new URL('../src/Frontend/package.json', import.meta.url))('sharp')
const hash = value => createHash('sha256').update(value).digest('hex')
const docker = (...args) => execFileSync('docker', args, { encoding: 'utf8' }).trim()

// Only the kept, local Aspire volumes. Never accept a database URL or remote Docker daemon.
if (process.env.DOCKER_HOST || !/^(npipe|unix):/.test(docker('context', 'inspect', '--format', '{{.Endpoints.docker.Host}}')))
  throw Error('Use a local Docker context without DOCKER_HOST.')
function container(volume) {
  const id = docker('ps', '--filter', 'volume=origin-dev-' + volume, '--format', '{{.ID}}')
  if (!/^[a-f0-9]{12}$/.test(id)) throw Error('Start one local Aspire instance with kept data.')
  return id
}
const postgres = container('postgres')
const files = container('files')
const endpoint = docker('port', files, '8333')
if (!/^127\.0\.0\.1:\d+$/.test(endpoint)) throw Error('Expected local Aspire file storage.')
const swagger = await fetch('http://localhost:5018/swagger/index.html', { redirect: 'error', signal: AbortSignal.timeout(10000) })
if (!swagger.ok || !(await swagger.text()).includes('Swagger UI')) throw Error('Start the Development API.')

function sql(input) {
  return execFileSync('docker', ['exec', '-i', postgres, 'sh', '-c',
    'PGPASSWORD=$POSTGRES_PASSWORD psql -XqAt -v ON_ERROR_STOP=1 -U postgres -d businessdb'],
    { input, encoding: 'utf8' }).trim()
}
if (!sql("select 1 from operations.stage_states where activity='public_publishing' and brand_id is null and approval_environment='local' and approval_revoked_at is null and pause_paused_at is null and (approval_ends_on is null or approval_ends_on >= current_date)"))
  throw Error('Approve public publishing locally for all brands first.')

const stores = [
  ...shops.map(({ slug, name, place }) => [slug, name, place, 'coffee']),
  ['doi-mok', 'ดอยหมอก', 'น่าน', 'coffee'],
  ['suan-fon', 'สวนฝน', 'เชียงใหม่', 'coffee'],
  // Add new shops at the end. The position is a part of every ID.
  ['bai-thi-sam', 'ใบที่สาม', 'เชียงราย', 'tea'],
  ['phong-chao', 'ผงเช้า', 'กรุงเทพมหานคร', 'matcha'],
  ['fak-suk', 'ฝักสุก', 'จันทบุรี', 'craft_chocolate'],
  ['ai-raek', 'ไอแรก', 'น่าน', 'tea'],
  ['ti-fong', 'ตีฟอง', 'เชียงใหม่', 'matcha'],
  ['suan-rom', 'สวนร่ม', 'ชุมพร', 'craft_chocolate'],
]
const names = [
  ['ดอยเช้าแดง','สวนป้าคำ','ลมหนาวแรก','แม่จันใต้','เมฆสามชั้น'],
  ['น้ำขึ้น','หาดทราย','เรือเช้า','ลมแล้ง','ฝั่งโขง'],
  ['จันทร์ต้องไหว','อังคารฟ้าใส','ศุกร์เย็นนี้','เสาร์ไม่รีบ','อาทิตย์ตื่นสาย'],
  ['หมอกขาว','ป่าสน','ยอดดอย','ทะเลดาว','ปลายฟ้า'],
  ['ฝนแรก','ใบชา','หลังฝน','สวนส้ม','หยดน้ำ'],
  ['ยอดอ่อน','ริมไร่','เช้าเก็บใบ','สันเขา','บ่ายลมโชย'],
  ['เช้าแรก','ก่อนงาน','ชามโปรด','สวนเงียบ','วันหยุด'],
  ['คลองลอย','ใต้ร่มไม้','สวนหลังบ้าน','ฝนหัวฤดู','หม้อเล็ก'],
  ['กาใบแรก','ไอเช้า','ระเบียงบ้าน','รอเพื่อน','ฟ้าหลังฝน'],
  ['ฟองนุ่ม','ชามกลม','เขียวตอนเช้า','พักบ่าย','ครัวเล็ก'],
  ['ร่มโกโก้','ปลายสวน','ทางเดินดิน','แดดสี่โมง','ของฝาก'],
]
const coffeeProfiles = [
  ['fresh', 'fruity', 'ส้มแมนดาริน แอปเปิลเขียว ชาดำ', 'เปรี้ยวสดใส จบสะอาด เหมาะกับการดริป'],
  ['sweet', 'floral', 'มะลิ น้ำผึ้ง ลิ้นจี่', 'หอมดอกไม้ หวานฉ่ำเมื่อกาแฟเย็นลง'],
  ['smooth', 'nutty', 'อัลมอนด์ คาราเมล นมสด', 'เนื้อสัมผัสนุ่ม หวานกลมกล่อม ดื่มง่าย'],
  ['intense', 'chocolate', 'ดาร์กช็อกโกแลต โกโก้ น้ำตาลทรายแดง', 'รสเข้มเต็มคำ เหมาะกับกาแฟนม'],
]
// Five kinds for each category, as coffee has five roasts. Each has two profiles that suit it: taste, tag, notes, text.
const kinds = {
  tea: [
    { title: 'ชาเขียว', terms: { type: 'green', processing: 'steamed' }, profiles: [
      ['fresh', 'vegetal', 'ใบไม้สด ถั่วลันเตา ผิวเลมอน', 'สดและสะอาด ฝาดน้อย'],
      ['smooth', 'toasted', 'ข้าวคั่ว ถั่วอบ หวานปลายลิ้น', 'นุ่ม ดื่มง่ายทั้งร้อนและเย็น']] },
    { title: 'ชาอู่หลง', terms: { type: 'oolong', processing: 'oxidized' }, profiles: [
      ['sweet', 'floral', 'กล้วยไม้ น้ำผึ้ง ลูกแพร์', 'หอมดอกไม้ชัด รินซ้ำได้หลายน้ำ'],
      ['smooth', 'honey', 'น้ำผึ้ง เนย ถั่วคั่ว', 'เนื้อน้ำชานุ่ม หวานยาวหลังกลืน']] },
    { title: 'ชาดำ', terms: { type: 'black', processing: 'oxidized' }, profiles: [
      ['intense', 'honey', 'มอลต์ น้ำตาลทรายแดง ลูกเกด', 'เข้มพอสำหรับใส่นม'],
      ['sweet', 'fruity', 'ลูกพลัม น้ำผึ้ง ส้ม', 'หวานแบบผลไม้สุก ดื่มเปล่าได้สบาย']] },
    { title: 'ชาขาว', terms: { type: 'white', processing: 'oxidized' }, profiles: [
      ['sweet', 'honey', 'เมลอน น้ำผึ้ง ดอกไม้แห้ง', 'เบาและหวานละมุน'],
      ['fresh', 'fruity', 'องุ่นขาว แตงกวา ดอกไม้ขาว', 'เบา ใส และสดชื่น']] },
    { title: 'ชาหมัก', terms: { type: 'dark', processing: 'fermented' }, profiles: [
      ['intense', 'earthy', 'ไม้เก่า โกโก้ ดินหลังฝน', 'เข้มลึก น้ำชาสีเข้ม'],
      ['smooth', 'earthy', 'พุทราจีน ไม้หอม น้ำตาลอ้อย', 'กลมและนุ่ม ไม่ฝาด']] },
  ],
  matcha: [
    { title: 'ชงแบบตี อูจิ', terms: { origin: 'uji', intended_use: 'whisking' }, profiles: [
      ['smooth', 'umami', 'สาหร่าย ครีม ถั่วขาว', 'เนื้อเนียน ตีกับน้ำเปล่าได้ ไม่ขมค้างคอ'],
      ['fresh', 'grassy', 'ใบไม้สด ถั่วลันเตา ครีม', 'เขียวสว่าง สดชื่นตั้งแต่จิบแรก']] },
    { title: 'ชงแบบตี นิชิโอะ', terms: { origin: 'nishio', intended_use: 'whisking' }, profiles: [
      ['sweet', 'sweet', 'นมข้าว น้ำผึ้ง ถั่วแระ', 'หวานปลายลิ้น ตีแล้วฟองละเอียด'],
      ['smooth', 'creamy', 'ครีมสด ถั่วขาว วานิลลา', 'นุ่มและกลม เหมาะกับคนเริ่มดื่ม']] },
    { title: 'ลาเต้ อูจิ', terms: { origin: 'uji', intended_use: 'latte' }, profiles: [
      ['intense', 'bitter', 'โกโก้ ใบชาเข้ม ถั่วคั่ว', 'เข้มพอให้รสชาอยู่เหนือนม'],
      ['smooth', 'nutty', 'อัลมอนด์ นม ข้าวคั่ว', 'เข้ากับนมสดและนมโอ๊ต']] },
    { title: 'ลาเต้ นิชิโอะ', terms: { origin: 'nishio', intended_use: 'latte' }, profiles: [
      ['sweet', 'creamy', 'ไวต์ช็อกโกแลต นม ถั่วแระ', 'หอมหวานโดยไม่ต้องใส่น้ำตาลมาก'],
      ['fresh', 'grassy', 'หญ้าอ่อน แอปเปิลเขียว นมสด', 'สดและเบา เหมาะกับลาเต้เย็น']] },
    { title: 'ทำขนม นิชิโอะ', terms: { origin: 'nishio', intended_use: 'culinary' }, profiles: [
      ['intense', 'bitter', 'ใบชาเข้ม โกโก้ ถั่วคั่ว', 'รสชัดแม้ผสมแป้งและเนย'],
      ['intense', 'umami', 'สาหร่าย ชาเข้ม ถั่ว', 'สีและรสชัดในไอศกรีมและขนมอบ']] },
  ],
  craft_chocolate: [
    { title: 'ไวต์ 35%', format: 'bar', cacao: 35, terms: { type: 'white' }, profiles: [
      ['sweet', 'caramel', 'คาราเมล วานิลลา นมข้น', 'หอมเนยโกโก้ หวานนวล'],
      ['smooth', 'nutty', 'แมคาเดเมีย นมสด เนย', 'เนื้อเนียน ละลายช้า']] },
    { title: 'นม 45%', format: 'pieces', cacao: 45, terms: { type: 'milk' }, profiles: [
      ['smooth', 'caramel', 'นมอุ่น คาราเมล เฮเซลนัต', 'นุ่ม หวานน้อยกว่าช็อกโกแลตนมทั่วไป'],
      ['sweet', 'nutty', 'น้ำผึ้ง อัลมอนด์ นมสด', 'หวานหอม หยิบกินทีละชิ้น']] },
    { title: 'ดาร์ก 64%', format: 'bar', cacao: 64, terms: { type: 'dark' }, profiles: [
      ['fresh', 'fruity', 'ผิวส้ม ราสป์เบอร์รี โกโก้', 'เปรี้ยวสว่างก่อน แล้วค่อยหวาน'],
      ['sweet', 'floral', 'ดอกไม้ น้ำผึ้ง ลิ้นจี่', 'หอมดอกไม้ จบหวาน']] },
    { title: 'ดาร์ก 72%', format: 'bar', cacao: 72, terms: { type: 'dark' }, profiles: [
      ['intense', 'earthy', 'ลูกเกด ไม้อบ โกโก้เข้ม', 'เข้มเต็มคำ รสค้างยาว'],
      ['fresh', 'fruity', 'เสาวรส เชอร์รี โกโก้', 'เปรี้ยวแบบผลไม้ จบสะอาด']] },
    { title: 'โกโก้ผง 100%', format: 'powder', cacao: 100, terms: { type: 'dark' }, profiles: [
      ['intense', 'earthy', 'โกโก้เข้ม ถั่วคั่ว ไม้อบ', 'ไม่ใส่น้ำตาล ชงกับนมหรือทำขนม'],
      ['smooth', 'nutty', 'โกโก้ นมอุ่น อัลมอนด์', 'ไม่ใส่น้ำตาล ละลายในนมอุ่นได้ง่าย']] },
  ],
}

function coffee(i, n) {
  const index = n * 5 + i
  const [taste, tag, notes, body] = coffeeProfiles[index % 4]
  const roast = Math.floor(n / 5)
  const origin = (n + i) % 2 ? 'nan' : 'chiang_rai'
  const variety = ['คาติมอร์','ทิปิกา','บูร์บอง'][index % 3]
  const bags = ['system-kraft', 'rim-khong', 'chet-wan-wan-chan', 'system-black', 'system-white']
  const bag = i === 2 ? 'chet-wan-wan-' + ['chan','suk','sao','athit'][n % 4] : bags[i]
  return {
    title: names[i][n % 5] + ' ' + ['คั่วอ่อน','คั่วกลางอ่อน','คั่วกลาง','คั่วกลางเข้ม','คั่วเข้ม'][roast],
    description: `กาแฟสายพันธุ์${variety} จาก${origin === 'nan' ? 'น่าน' : 'เชียงราย'} ${body}`,
    notes, taste, cacao: null, grams: [200, 500], price: 220 + (index * 17 % 39) * 10, more: 2.3,
    picture: 'site/assets/bags/' + bag,
    terms: {
      taste, tag, format: 'whole_bean', origin,
      roast: ['light','medium_light','medium','medium_dark','dark'][roast],
      process: ['washed','natural','honey','anaerobic'][(i + roast + n) % 4],
    },
  }
}

function other(category, i, n) {
  const row = Math.floor(n / 5)
  const kind = kinds[category][row]
  const [taste, tag, notes, body] = kind.profiles[n % 2]
  const second = (n + i) % 2 === 1
  const step = (n * 5 + i) * 7 % 12
  const own = {
    tea: () => ({
      intro: `${kind.title}จาก${second ? 'น่าน' : 'เชียงราย'}`,
      terms: { origin: second ? 'nan' : 'chiang_rai', format: n % 5 === 4 ? 'tea_bag' : 'loose_leaf' },
      grams: [50, 100], price: 180 + step * 20,
    }),
    matcha: () => ({
      intro: `มัทฉะจาก${kind.terms.origin === 'uji' ? 'อูจิ' : 'นิชิโอะ'}`,
      terms: { format: 'powder' }, grams: [30, 100], price: (row < 2 ? 490 : row < 4 ? 320 : 220) + step * 20,
    }),
    craft_chocolate: () => ({
      intro: `${kind.format === 'powder' ? 'ผงโกโก้' : 'ช็อกโกแลต'}จากโกโก้${second ? 'ชุมพร' : 'จันทบุรี'}`,
      terms: { cacao_origin: second ? 'chumphon' : 'chanthaburi', format: kind.format },
      grams: kind.format === 'powder' ? [150, 300] : [50, 100], price: 120 + step * 10,
    }),
  }[category]()
  return {
    title: names[i][n % 5] + ' ' + kind.title, description: own.intro + ' ' + body,
    notes, taste, cacao: kind.cacao ?? null, grams: own.grams, price: own.price, more: 1.9,
    picture: `tools/seed-packs/${stores[i][0]}-${row}`,
    terms: { taste, tag, ...kind.terms, ...own.terms },
  }
}

function cover(category, i, n, pack) {
  const row = Math.floor(n / 5)
  const slot = (n + i) % 4
  if (slot === 0) return { picture: pack }
  if (slot === 2 && category !== 'coffee')
    return { picture: pack, mat: ['#efe4cf', '#b9ccbf', '#edd1c8', '#39434a'][(row + i) % 4] }

  const colour = (i + Math.floor(n / 4)) % 3
  const coffeeShots = [
    ['kraft','black','white'], ['blue','orange','purple'],
    ['kraft-flat','black-flat','white-flat'], ['drip','espresso','iced'],
  ]
  const photo = {
    coffee: coffeeShots[slot === 1 && n % 8 >= 4 ? 0 : slot][colour],
    tea: slot === 3 ? 'pot' : ['green','oolong','red','silver','fermented'][row],
    matcha: ['whisk','bowl','garden'][(n + i) % 3],
    craft_chocolate: (slot === 3 ? ['ivory','milk','dark','foil','jar'] : ['ivory','milk','foil','dark','cocoa'])[row],
  }[category]
  return { picture: 'tools/seed-photos/' + photo }
}

// Only for `before`.
const greeting = {
  coffee: place => 'โรงคั่วจาก' + place + ' เลือกกาแฟตามรสที่ชอบได้เลย',
  tea: place => 'แบรนด์ชาจาก' + place + ' เลือกชาตามรสที่ชอบได้เลย',
  matcha: place => 'แบรนด์มัทฉะจาก' + place + ' เลือกตามรสและวิธีชงได้เลย',
  craft_chocolate: place => 'คนทำช็อกโกแลตจาก' + place + ' เลือกตามรสที่ชอบได้เลย',
}
const brands = []
const products = []
for (const [i, [slug, name, place, category]] of stores.entries()) {
  const id = (kind, n = 0) => `5eed2027-${i.toString(16).padStart(4, '0')}-4000-8000-${kind}${String(n).padStart(11, '0')}`
  const brand = id(1)
  // Keep keys in ordinal order for StorefrontContent.Fingerprint.
  const channel = id(9)
  const look = identities[slug]
  const pictures = []
  const picture = name => {
    const file = [name + '.svg', name + '.webp'].map(x => 'tools/seed-shops/' + slug + '-' + x)
      .find(x => existsSync(new URL('../' + x, import.meta.url)))
    if (!file) throw Error(`No picture ${name} for ${slug}.`)
    const image = { id: id('a', pictures.length), key: randomBytes(32).toString('hex'), file,
      type: file.endsWith('.svg') ? 'image/png' : 'image/jpeg' }
    pictures.push(image)
    return image.id
  }
  const theme = { bannerImageId: picture('banner'), logoImageId: picture('logo'), palette: look.palette, template: look.template }
  const sellsProducts = { id: id(3), productIds: Array.from({ length: 12 }, (_, n) => id(4, n)), schemaVersion: 1, type: 'products' }
  const contact = { channelIds: [channel], id: id(2, 1), schemaVersion: 1, type: 'contact' }
  const story = { heading: look.story[0], id: id(2, 2), imageAlt: look.alt, imageId: picture('story'), schemaVersion: 1,
    text: look.story[1], type: 'story' }
  const gallery = look.gallery && { heading: look.gallery[0], id: id(2, 3),
    images: look.gallery.slice(1).map((alt, n) => ({ alt, imageId: picture('gallery-' + (n + 1)) })), schemaVersion: 1, type: 'gallery' }
  const content = {
    blocks: [
      { heading: look.greeting[0], id: id(2), schemaVersion: 1, text: look.greeting[1], type: 'hero' },
      ...{ products: [sellsProducts, story, gallery], story: [story, sellsProducts, gallery],
        gallery: [gallery, sellsProducts, story] }[look.template].filter(Boolean),
      contact,
    ],
    schemaVersion: 1, theme,
  }
  // What this seed published before, without and with a channel.
  const plain = { heading: name, id: id(2), schemaVersion: 1, text: greeting[category](place), type: 'hero' }
  const before = [[plain, sellsProducts], [plain, sellsProducts, contact]].map(blocks => hash(JSON.stringify({ blocks,
    schemaVersion: 1, theme: { palette: ['cream','stone','indigo','forest','straw'][i % 5], template: 'products' } })))
  brands.push({ brand, slug, name, place, category, content, fingerprint: hash(JSON.stringify(content)), before, pictures,
    // A reserved name, so that no link leads to a real shop.
    channel, address: 'https://example.com/' + slug })
  for (let n = 0; n < 25; n++) {
    const details = category === 'coffee' ? coffee(i, n) : other(category, i, n)
    products.push({
      brand, category, product: id(4,n), image: id(5,n), revision: id(6,n), small: id(7,n), large: id(8,n),
      age: n * 5 + i % 5, key: randomBytes(32).toString('hex'),
      availability: n === 23 ? 'coming_soon' : n === 24 ? 'sold_out' : 'available',
      ...details, ...cover(category, i, n, details.picture),
    })
  }
}

const json = rows => "'" + JSON.stringify(rows).replaceAll("'", "''") + "'"
// Each shop is there with all its products, or not at all.
const existing = sql(`select b.id,b.slug,(select count(*) from catalogue.products p where p.brand_id=b.id and p.id::text like '5eed2027-%')
  from seller.brands b where b.slug in (select value->>'slug' from json_array_elements(${json(brands)})) or b.id::text like '5eed2027-%'`)
  .split(/\r?\n/).filter(Boolean)
const complete = new Set(brands.filter(b => existing.includes(`${b.brand}|${b.slug}|25`)).map(b => b.brand))
if (complete.size !== existing.length) throw Error('Shop address conflict or incomplete seed. No data changed.')

// Shops that still show an earlier page of this seed get the current one. A shop whose page was changed since stays as it is.
const late = complete.size ? new Set(sql(`select b.brand
from jsonb_to_recordset(${json(brands.filter(b => complete.has(b.brand)))}) as b(brand uuid, channel uuid, before jsonb, pictures jsonb)
join content.storefronts s on s.brand_id=b.brand
join content.storefront_versions v on v.brand_id=s.brand_id and v.id=s.current_version_id and b.before ? v.content_hash
join content.publications p on p.brand_id=s.brand_id and p.id=s.acknowledged_publication_id
  and p.version_id=v.id and p.generation=s.publication_generation
where not exists (select from seller.channels c where c.brand_id=b.brand and c.id<>b.channel)
  and not exists (select from content.images i where i.brand_id=b.brand and b.pictures @> jsonb_build_array(jsonb_build_object('id',i.id)))`)
  .split(/\r?\n/).filter(Boolean)) : new Set()

const config = JSON.parse(docker('exec', files, 'cat', '/etc/s3.json'))
const logins = { 'product-images': 'images', 'storefront-images': 'storefront-images' }
function object(bucket, key, ...args) {
  const { accessKey, secretKey } = config.identities.find(x => x.name === logins[bucket]).credentials[0]
  execFileSync('curl', ['-q', '--noproxy', '*', '-fsS', '--aws-sigv4', 'aws:amz:us-east-1:s3',
    '-K', '-', ...args, `http://${endpoint}/${bucket}/${key}`],
    { input: `user = "${accessKey}:${secretKey}"\n` })
}

/** Stores the files, then runs `commit`. If that fails, the files that no image uses are deleted again. */
async function withFiles(bucket, table, files, commit) {
  const dir = mkdtempSync(join(tmpdir(), 'origin-storefront-'))
  const uploaded = []
  try {
    const rendered = new Set()
    for (const { key, name, type, render } of files) {
      const path = join(dir, name)
      if (!rendered.has(path)) {
        await render().toFile(path)
        rendered.add(path)
      }
      object(bucket, key, '-H', 'Content-Type: ' + type, '-T', path)
      uploaded.push(key)
    }
    await commit()
  } catch (error) {
    // A disconnected client may have missed a successful commit.
    const used = new Set(sql(`select object_key from ${table} where brand_id::text like '5eed2027-%'`).split(/\r?\n/))
    for (const key of uploaded) {
      if (!used.has(key)) object(bucket, key, '-X', 'DELETE')
    }
    throw error
  } finally {
    rmSync(dir, { recursive: true })
  }
}

const open = file => sharp(fileURLToPath(new URL('../' + file, import.meta.url)))
const storePages = (shops, commit) => withFiles('storefront-images', 'content.images',
  shops.flatMap(({ pictures }) => pictures.map(({ key, file, type }) => ({ key, type,
    name: basename(file) + (type === 'image/png' ? '.png' : '.jpg'),
    render: () => type === 'image/png' ? open(file).png() : open(file).jpeg({ quality: 88 }) }))), commit)

if (late.size) {
  const update = `begin;
create temporary table late as
select b.*, gen_random_uuid() as page, gen_random_uuid() as publication, s.version + 1 as number, v.saved_by as owner_id
from jsonb_to_recordset(${json(brands.filter(b => late.has(b.brand)))})
  as b(brand uuid, content jsonb, fingerprint text, channel uuid, address text, before jsonb, pictures jsonb)
join content.storefronts s on s.brand_id=b.brand
join content.storefront_versions v on v.brand_id=s.brand_id and v.id=s.current_version_id and b.before ? v.content_hash
for update of s;
do $$ begin
  if (select count(*) from late) <> ${late.size} then raise exception 'A shop has changed. Run the seed again.'; end if;
end $$;
insert into seller.channels(id,brand_id,type,address,version,created_at)
select channel,brand,'website',address,1,now() from late
where not exists (select from seller.channels c where c.brand_id=brand);
insert into content.images(brand_id,id,object_key,content_type,rights_confirmed_by,rights_confirmed_at,state)
select brand,p.id,p.key,p.type,owner_id,now(),'Active' from late, jsonb_to_recordset(pictures) as p(id uuid, key text, type text);
insert into content.storefront_versions(brand_id,id,number,save_id,content_hash,schema_version,saved_by,saved_at,content)
select brand,page,number,gen_random_uuid(),fingerprint,1,owner_id,now(),content from late;
insert into content.version_images(brand_id,version_id,image_id)
select brand,page,p.id from late, jsonb_to_recordset(pictures) as p(id uuid);
insert into content.publications(brand_id,id,version_id,generation,status,requested_by,requested_at,finished_at)
select brand,publication,page,s.publication_generation+1,'acknowledged',owner_id,now(),now()
from late join content.storefronts s on s.brand_id=brand;
update content.storefronts s set version=number,current_version_id=page,acknowledged_publication_id=publication,
  publication_generation=s.publication_generation+1,updated_at=now() from late where s.brand_id=brand;
`
  sql(update + 'rollback;')
  await storePages(brands.filter(b => late.has(b.brand)), () => sql(update + 'commit;'))
  console.log(`Gave ${late.size} shops their own page.`)
}

// Shop, product and days since the first day. Two brands share a day of the stage, a taste and the spotlight. All covers
// are cut-outs, and no shop has more than the three campaigns that a brand can have.
const wanted = [
  ['product_launch', 'chet-wan', [10], 0, 7],
  ['product_launch', 'ban-tawan-sai', [8], 1, 7],
  ['product_launch', 'ai-raek', [8], 1, 7],
  ['product_launch', 'fak-suk', [13], 3, 7],
  ['product_launch', 'phong-chao', [18], 5, 7],
  ['featured_product', 'suan-rom', [10], 0, 14],
  ['featured_product', 'ai-raek', [16], 2, 14],
  ['featured_product', 'fak-suk', [9], 4, 14],
  ['featured_product', 'ti-fong', [11], 1, 14],
  ['featured_product', 'phong-chao', [10], 6, 14],
  ['brand_spotlight', 'bai-thi-sam', [3, 11], 3, 14,
    'คนเก็บชามักหยุดที่ใบที่สอง เราเก็บใบที่สามมาทำด้วย เพราะให้ความหวานที่อยู่นานกว่า ชาทุกตัวจึงรินซ้ำได้อย่างน้อยสามน้ำ'],
  ['brand_spotlight', 'rim-khong', [3, 7], 0, 14,
    'เราคั่วแค่วันอังคารกับวันศุกร์ เพื่อให้มีเวลาชิมทุกหม้อก่อนแพ็ก ถ้าหม้อไหนรสไม่ตรง เราไม่ส่งออก'],
].map(toCampaign)
// Three days ago, for two weeks. Five shops join with a product that no other demo campaign has.
const season = { name: 'ของขวัญต้นปี', text: 'กล่องเดียวมีทั้งคนดื่มกาแฟ คนดื่มชา และคนที่ขอแค่ช็อกโกแลต', started: 3, days: 14, limit: 10 }
const joined = [['chet-wan', 18], ['ai-raek', 12], ['fak-suk', 17], ['phong-chao', 6], ['suan-rom', 22]]
  .map(([slug, position]) => toCampaign(['seasonal_collection', slug, [position], season.started, season.days]))

function toCampaign([type, slug, positions, started, days, text = null]) {
  const { brand } = brands.find(b => b.slug === slug)
  const own = products.filter(p => p.brand === brand)
  return { type, brand, products: positions.map(n => own[n].product), started, days, text }
}

/**
 * Adds approved campaigns to the demo shops, unless one of an earlier run has this day, and a season on its own, unless
 * another one has one of its days. Other campaigns and seasons stay as they are.
 */
function addCampaigns() {
  const today = "(now() at time zone 'Asia/Bangkok')::date"
  const isRunning = sql(`select exists (select from campaigns.campaigns where id::text like '5eed2027-%' and status='approved'
    and type<>'seasonal_collection' and ${today} between first_day and first_day + days - 1)`) === 't'
  const hasSeason = sql(`select exists (select from campaigns.seasons where first_day < ${today} - ${season.started} + ${season.days}
    and last_day >= ${today} - ${season.started})`) === 't'
  if (isRunning) console.log('Demo campaigns are running already. None added.')
  if (hasSeason) console.log('A season has one of these days already. None added.')
  if (isRunning && hasSeason) return
  if (!sql("select 1 from operations.stage_states where activity='campaigns' and brand_id is null and approval_environment='local' and approval_revoked_at is null and pause_paused_at is null and (approval_ends_on is null or approval_ends_on >= current_date)"))
    throw Error('The shops are ready. Approve campaigns locally for all brands, then run this again to add campaigns.')
  const rows = [...(isRunning ? [] : wanted), ...(hasSeason ? [] : joined)]
  const added = sql(readFileSync(new URL('./seed-campaigns.sql', import.meta.url), 'utf8')
    .replace(':campaigns', () => json(rows)).replace(':season', () => json(season)))
  console.log(`Added ${added} of ${rows.length} demo campaigns${hasSeason ? '' : ', with a season'}.`
    + (+added < rows.length ? ' The others need a product or a story image that is no longer published.' : ''))
}

const newBrands = brands.filter(b => !complete.has(b.brand))
const refresh = process.argv.includes('--refresh-images')
if (refresh && newBrands.length) throw Error('Seed all shops before refreshing images.')
const targets = products.filter(p => refresh || !complete.has(p.brand))
if (!targets.length) {
  console.log(`All ${brands.length} demo shops already exist. No shop added.`)
  addCampaigns()
  process.exit(0)
}

// Only replace covers still shared by the original published version and untouched draft.
const seed = refresh ? `begin;
do $refresh$
declare changed int;
begin
  update catalogue.images i set object_key=p.key
  from jsonb_to_recordset(${json(targets.map(({brand,product,image,revision,key}) =>
    ({brand,product,image,revision,key})))}) p(brand uuid,product uuid,image uuid,revision uuid,key text)
  join catalogue.drafts d on d.brand_id=p.brand and d.product_id=p.product and d.cover_image_id=p.image and d.version=3
  join catalogue.listing_revisions r on r.brand_id=p.brand and r.product_id=p.product
    and r.id=p.revision and r.cover_image_id=p.image and r.status='published'
  where i.brand_id=p.brand and i.product_id=p.product and i.id=p.image and i.state='Active' and i.content_type='image/png';
  get diagnostics changed = row_count;
  if changed <> ${targets.length} then raise exception 'Seed covers have changed'; end if;
end $refresh$;` : readFileSync(new URL('./seed-storefront.sql', import.meta.url), 'utf8')
  .replace(':brands', () => json(newBrands)).replace(':products', () => json(targets))
sql(seed + '\nrollback;')

const covers = targets.map(({ key, picture, mat }) => ({ key, type: 'image/png', name: basename(picture) + (mat ?? '') + '.png',
  render: () => {
    const photo = open(picture + '.webp')
    if (mat) photo.trim().resize(400, 400, { fit: 'contain', background: mat })
      .flatten({ background: mat }).extend({ top: 50, bottom: 50, left: 50, right: 50, background: mat })
    return photo.png()
  } }))
await storePages(newBrands, () => withFiles('product-images', 'catalogue.images', covers, () => sql(seed + '\ncommit;')))
console.log(refresh ? `Refreshed ${targets.length} demo covers.`
  : `Added ${newBrands.length} shops, ${targets.length} products and ${targets.length * 2} packs.`)
addCampaigns()
