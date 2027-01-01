/*
 * Made-up campaigns, until the campaigns of Release 2 have an API. They show products of the local demo shops, which
 * `tools/seed-storefront.mjs` adds. Without those shops, the home page has no campaigns.
 */

export interface CampaignProduct {
  slug: string
  productId: string
}

/** The position of a shop and of its product in the seed make the ID. Choose products whose cover is a cut-out. */
const product = (slug: string, shop: number, position: number): CampaignProduct => ({
  slug,
  productId: `5eed2027-${shop.toString(16).padStart(4, '0')}-4000-8000-4${String(position).padStart(11, '0')}`,
})

/** Featured Product. One for each taste, and shown only beside that taste. */
export const featured = [
  product('suan-rom', 10, 10),
  product('ai-raek', 8, 16),
  product('ti-fong', 9, 11),
  product('phong-chao', 6, 10),
]

/** Brand Spotlight. The products are of one shop. */
export const spotlight = {
  text: 'คนเก็บชามักหยุดที่ใบที่สอง เราเก็บใบที่สามมาทำด้วย เพราะให้ความหวานที่อยู่นานกว่า ชาทุกตัวจึงรินซ้ำได้อย่างน้อยสามน้ำ',
  image: { src: '/home/tea-leaf.webp', alt: 'มือกำลังเด็ดยอดชาอ่อนในสวน' },
  products: [product('bai-thi-sam', 5, 3), product('bai-thi-sam', 5, 11)],
}

/** Seasonal Collection. */
export const season = {
  name: 'ของขวัญต้นปี',
  text: 'กล่องเดียวมีทั้งคนดื่มกาแฟ คนดื่มชา และคนที่ขอแค่ช็อกโกแลต',
  /** Days that are left, counted from today so that the sample never runs out. */
  daysLeft: 9,
  products: [
    product('chet-wan', 2, 18),
    product('ai-raek', 8, 8),
    product('fak-suk', 7, 13),
    product('phong-chao', 6, 6),
    product('suan-rom', 10, 22),
  ],
}
