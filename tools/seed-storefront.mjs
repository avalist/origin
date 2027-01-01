import { execFileSync } from 'node:child_process'
import { createHash, randomBytes } from 'node:crypto'
import { mkdtempSync, readFileSync, rmSync } from 'node:fs'
import { createRequire } from 'node:module'
import { fileURLToPath } from 'node:url'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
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
  ...shops.map(({ slug, name, place }) => [slug, name, place]),
  ['doi-mok', 'ดอยหมอก', 'น่าน'],
  ['suan-fon', 'สวนฝน', 'เชียงใหม่'],
]
const profiles = [
  ['fresh', 'fruity', 'ส้มแมนดาริน แอปเปิลเขียว ชาดำ', 'เปรี้ยวสดใส จบสะอาด เหมาะกับการดริป'],
  ['sweet', 'floral', 'มะลิ น้ำผึ้ง ลิ้นจี่', 'หอมดอกไม้ หวานฉ่ำเมื่อกาแฟเย็นลง'],
  ['smooth', 'nutty', 'อัลมอนด์ คาราเมล นมสด', 'เนื้อสัมผัสนุ่ม หวานกลมกล่อม ดื่มง่าย'],
  ['intense', 'chocolate', 'ดาร์กช็อกโกแลต โกโก้ น้ำตาลทรายแดง', 'รสเข้มเต็มคำ เหมาะกับกาแฟนม'],
]
const names = [
  ['ดอยเช้าแดง','สวนป้าคำ','ลมหนาวแรก','แม่จันใต้','เมฆสามชั้น'],
  ['น้ำขึ้น','หาดทราย','เรือเช้า','ลมแล้ง','ฝั่งโขง'],
  ['จันทร์ต้องไหว','อังคารฟ้าใส','ศุกร์เย็นนี้','เสาร์ไม่รีบ','อาทิตย์ตื่นสาย'],
  ['หมอกขาว','ป่าสน','ยอดดอย','ทะเลดาว','ปลายฟ้า'],
  ['ฝนแรก','ใบชา','หลังฝน','สวนส้ม','หยดน้ำ'],
]
const bags = ['system-kraft', 'rim-khong', 'chet-wan-wan-chan', 'system-black', 'system-white']
const brands = []
const products = []
for (const [i, [slug, name, place]] of stores.entries()) {
  const id = (kind, n = 0) => `5eed2027-000${i}-4000-8000-${kind}${String(n).padStart(11, '0')}`
  const brand = id(1)
  // Keep keys in ordinal order for StorefrontContent.Fingerprint.
  const content = {
    blocks: [
      { heading: name, id: id(2), schemaVersion: 1, text: 'โรงคั่วจาก' + place + ' เลือกกาแฟตามรสที่ชอบได้เลย', type: 'hero' },
      { id: id(3), productIds: Array.from({ length: 12 }, (_, n) => id(4, n)), schemaVersion: 1, type: 'products' },
    ],
    schemaVersion: 1,
    theme: { palette: ['cream','stone','indigo','forest','straw'][i], template: 'products' },
  }
  brands.push({ brand, slug, name, place, content, fingerprint: hash(JSON.stringify(content)) })
  for (let n = 0; n < 25; n++) {
    const index = n * 5 + i
    const [taste, tag, notes, body] = profiles[index % 4]
    const roast = Math.floor(n / 5)
    const origin = (n + i) % 2 ? 'nan' : 'chiang_rai'
    const variety = ['คาติมอร์','ทิปิกา','บูร์บอง'][index % 3]
    const title = names[i][n % 5] + ' ' + ['คั่วอ่อน','คั่วกลางอ่อน','คั่วกลาง','คั่วกลางเข้ม','คั่วเข้ม'][roast]
    const description = `กาแฟสายพันธุ์${variety} จาก${origin === 'nan' ? 'น่าน' : 'เชียงราย'} ${body}`
    const bag = i === 2 ? 'chet-wan-wan-' + ['chan','suk','sao','athit'][n % 4] : bags[i]
    products.push({
      brand, product: id(4,n), image: id(5,n), revision: id(6,n), small: id(7,n), large: id(8,n),
      title, description, notes, taste, tag, origin, bag, age: index, key: randomBytes(32).toString('hex'),
      roast: ['light','medium_light','medium','medium_dark','dark'][roast],
      process: ['washed','natural','honey','anaerobic'][(i + roast + n) % 4],
      price: 220 + (index * 17 % 39) * 10,
      availability: n === 23 ? 'coming_soon' : n === 24 ? 'sold_out' : 'available',
    })
  }
}

const json = rows => "'" + JSON.stringify(rows).replaceAll("'", "''") + "'"
const existing = sql(`select id,slug from seller.brands where slug in (select value->>'slug' from json_array_elements(${json(brands)})) or id::text like '5eed2027-%'`)
if (existing) {
  const rows = existing.split(/\r?\n/)
  if (rows.length !== brands.length || !brands.every(b => rows.includes(b.brand + '|' + b.slug)) ||
      sql(`select count(*) from jsonb_to_recordset(${json(products)}) p(brand uuid, product uuid)
           join catalogue.products on brand_id=p.brand and id=p.product`) !== String(products.length))
    throw Error('Shop address conflict or incomplete seed. No data changed.')
  console.log('All five demo shops already exist. Nothing added.')
  process.exit(0)
}

const seed = readFileSync(new URL('./seed-storefront.sql', import.meta.url), 'utf8')
  .replace(':brands', () => json(brands)).replace(':products', () => json(products))
sql(seed + '\nrollback;')

const config = JSON.parse(docker('exec', files, 'cat', '/etc/s3.json'))
const { accessKey, secretKey } = config.identities.find(x => x.name === 'images').credentials[0]
function object(key, ...args) {
  execFileSync('curl', ['-q', '--noproxy', '*', '-fsS', '--aws-sigv4', 'aws:amz:us-east-1:s3',
    '-K', '-', ...args, `http://${endpoint}/product-images/${key}`],
    { input: `user = "${accessKey}:${secretKey}"\n` })
}

const dir = mkdtempSync(join(tmpdir(), 'origin-storefront-'))
const uploaded = []
try {
  for (const bag of new Set(products.map(p => p.bag))) {
    await sharp(fileURLToPath(new URL('../site/assets/bags/' + bag + '.webp', import.meta.url)))
      .png().toFile(join(dir, bag + '.png'))
  }
  for (const { key, bag } of products) {
    object(key, '-H', 'Content-Type: image/png', '-T', join(dir, bag + '.png'))
    uploaded.push(key)
  }
  sql(seed + '\ncommit;')
  console.log('Added 5 shops, 125 products and 250 packs.')
} catch (error) {
  // A disconnected client may have missed a successful commit.
  const used = new Set(sql("select object_key from catalogue.images where brand_id::text like '5eed2027-%'").split(/\r?\n/))
  for (const key of uploaded) {
    if (!used.has(key)) object(key, '-X', 'DELETE')
  }
  throw error
} finally {
  rmSync(dir, { recursive: true })
}


