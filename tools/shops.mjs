// ข้อมูลสมมติทั้งหมด: แทนด้วยข้อมูลจริงของโรงคั่วก่อนเปิดใช้
//
// ถุงมี 3 ระดับ ตั้งที่ร้าน (bag) และกาแฟแต่ละตัวตั้ง bag ของตัวเองทับได้
//   system   ถุงของระบบ เลือก color: 'kraft' | 'white' | 'black'
//   blank    รูปถุงเปล่าของร้าน ระบบวางฉลากให้ที่ area [ซ้าย, บน, กว้าง, สูง] เป็น % ของภาพ
//   printed  รูปถุงที่พิมพ์ลายแล้ว ระบบไม่วางฉลาก ต้องตั้งแยกกาแฟแต่ละตัว
// ไฟล์รูป (src) อยู่ใน site/assets/bags/ เป็น WebP พื้นโปร่งใส 720×1216 ถุงหน้าตรงชิดขอบล่าง
// tone บอกความสว่างของถุง: 'light' | 'mid' | 'dark' เพื่อให้ขอบไม่จมหายบนฉากแต่ละสี
// angle: true ใช้กับถุงที่ถ่ายเฉียงและเห็นด้านข้างขวา เงาจะวางตามแนวฐานถุง
// label { paper, ink } คือสีฉลาก  logo คือเส้น SVG ในกรอบ 24×24
//
// status: ready = พร้อมส่ง, low = ใกล้หมด, order = คั่วหลังสั่ง, out = หมด
//
// taste คือรสหลักของกาแฟ และเป็นตัวกำหนดสีฉากหลังถุงทุกหน้า
//   cham สดชื่น = --taste-bright    hom หอมหวาน = --taste-sweet    man นุ่มนวล = --taste-smooth    khem เข้มข้น = --taste-bold
// gloss ขึ้นเป็น tooltip ไม่กินพื้นที่บนหน้า, find คือคำที่ใช้ค้นเจอเพิ่ม
// feature คือกาแฟที่ขึ้นหน้าแรกของร้าน
export const tastes = [
  { id: 'cham', word: 'สดชื่น', gloss: 'ผลไม้ เปรี้ยวสว่าง', find: 'ผลไม้ เปรี้ยว' },
  { id: 'hom', word: 'หอมหวาน', gloss: 'ดอกไม้ น้ำผึ้ง', find: 'ดอกไม้' },
  { id: 'man', word: 'นุ่มนวล', gloss: 'ถั่ว ช็อกโกแลต', find: 'ถั่ว' },
  { id: 'khem', word: 'เข้มข้น', gloss: 'คั่วเข้ม ดาร์ก', find: 'ดาร์ก' },
];

export const grinds = ['เมล็ด', 'ดริป', 'เอสเปรสโซ', 'มอคค่าพอท', 'เฟรนช์เพรส'];

// ร้านที่เล่าเรื่องเต็มบนหน้าแรก เปลี่ยน slug ตรงนี้เพื่อหมุนเวียนให้ร้านอื่น
export const spotlight = 'ban-tawan-sai';

// เวิร์กช็อปและงานกาแฟบนหน้าแรก เรียงตามวันให้เอง งานที่ใกล้ที่สุดเป็นตัวใหญ่ แสดงไม่เกิน 3 งาน งานที่ผ่านไปแล้วหายไปเอง
//   shop  slug ของร้านที่จัด   day  ปี-เดือน-วัน (ค.ศ.)
//   book  ลิงก์จอง ใส่แล้วปุ่มเปลี่ยนเป็น "จองที่นั่ง" ถ้าไม่ใส่ ปุ่มพาไปหน้าร้าน
//   ad    true เมื่อร้านจ่ายเงินลงโฆษณา หน้าเว็บจะขึ้นคำว่า "โฆษณา" กำกับ
export const events = [
  { shop: 'ban-tawan-sai', day: '2027-01-16', time: '9.30–12.30 น.', seats: 6, name: 'คั่วหม้อแรกของคุณ', text: 'เลือกเมล็ดดิบ คุมไฟเองหนึ่งหม้อ แล้วเอากาแฟที่คั่วกลับบ้าน <span class="w">มือใหม่ก็มาได้</span>' },
  { shop: 'rim-khong', day: '2027-01-24', time: '8.00–10.00 น.', seats: 12, name: 'ชิมกาแฟเช้าริมโขง', text: 'ชิมสี่ตัวเทียบกันทีละช้อน หัดแยกรสเปรี้ยว หวาน และขม' },
  { shop: 'chet-wan', day: '2027-02-06', time: '13.00–15.00 น.', seats: 8, name: 'ดริปให้ได้รสเดิม', text: 'ชงตัวเดียวกันสามแบบ ดูว่าการบดกับน้ำเปลี่ยนรสตรงไหน' },
];

export const shops = [
  {
    slug: 'ban-tawan-sai', name: 'บ้านตะวันสาย', place: 'เชียงราย', shipping: 50,
    tagline: ['โรงคั่วเล็กจากเชียงราย คั่วทีละหม้อ', 'เลือกจากรสที่ชอบ แล้วเทียบระดับคั่วได้ทันที'],
    bag: { type: 'system', color: 'kraft' },
    label: { paper: '#f0f2ec', ink: '#1b211a' },
    logo: 'M3 18h18M6 18a6 6 0 0 1 12 0M12 5v3M4.5 9.5l2 1.6M19.5 9.5l-2 1.6',
    photos: { hero: 'hands.webp', heroAlt: 'มือกำลังคัดเมล็ดในถาดพักของเครื่องคั่ว', heroAt: '50% 85%', story: 'cherries.webp', storyAlt: 'สองมือประคองผลกาแฟสุก', storyAt: '50% 50%' },
    feature: 'doi-chao-daeng',
    story: ['หม้อเล็ก คั่วบ่อย', 'บ้านตะวันสายเริ่มจากเครื่องคั่วตัวเดียวหลังบ้าน เราซื้อเมล็ดจากสวนที่รู้จักกันในภาคเหนือ คั่วทีละหม้อ แล้วพักให้กาแฟคลายตัวก่อนแพ็ก', 'ตัวที่คั่วไว้แล้วบอกวันคั่วบนฉลาก ตัวที่ยังไม่คั่วจะเริ่มหลังได้รับออเดอร์'],
    coffees: [
      { slug: 'doi-chao-daeng', taste: 'cham', name: 'ดอยเช้าแดง', notes: 'ส้ม น้ำผึ้ง ชาดำ', origin: 'เชียงราย', process: 'Washed', variety: 'คาติมอร์', altitude: '1,300 ม.', roast: 2, p200: 320, p500: 740, status: 'ready', when: '22 ธ.ค.', about: 'เปรี้ยวสดแบบส้ม ตามด้วยความหวานของน้ำผึ้ง จบสะอาดเหมือนชาดำ เหมาะกับดริปร้อนตอนเช้า' },
      { slug: 'suan-pa-kham', taste: 'man', name: 'สวนป้าคำ', notes: 'ช็อกโกแลต ถั่วคั่ว น้ำตาลอ้อย', origin: 'น่าน', process: 'Washed', variety: 'คาติมอร์', altitude: '1,150 ม.', roast: 3, p200: 280, p500: 650, status: 'ready', when: '22 ธ.ค.', about: 'หวานนวล เปรี้ยวน้อย ดื่มง่ายทุกวัน ใส่นมแล้วยังได้รสช็อกโกแลตชัด' },
      { slug: 'lom-nao-raek', taste: 'hom', name: 'ลมหนาวแรก', notes: 'เบอร์รี ดอกไม้ ไวน์แดง', origin: 'เชียงใหม่', process: 'Natural', variety: 'ทิปิกา', altitude: '1,450 ม.', roast: 1, p200: 420, p500: 980, status: 'low', stock: 4, when: '20 ธ.ค.', about: 'กลิ่นผลไม้สุกชัดตั้งแต่เปิดถุง เนื้อสัมผัสฉ่ำ เหมาะกับคนที่ชอบกาแฟหอมจัดและคั่วอ่อน' },
      { slug: 'mae-chan-tai', taste: 'hom', name: 'แม่จันใต้', notes: 'มังคุด พลัมแห้ง ดอกไม้', origin: 'เชียงราย', process: 'Anaerobic', variety: 'คาทูร์รา', altitude: '1,400 ม.', roast: 1, p200: 440, p500: 1020, status: 'ready', when: '22 ธ.ค.', about: 'หอมผลไม้สุกก่อนจิบ หวานลึกแบบพลัมแห้ง ลองดื่มตอนกาแฟเริ่มอุ่น กลิ่นดอกไม้จะชัดขึ้น', bag: { type: 'printed', src: 'ban-tawan-sai-mae-chan-tai.webp', tone: 'light', angle: true } },
      { slug: 'mek-sam-chan', taste: 'man', name: 'เมฆสามชั้น', notes: 'คาราเมล แอปเปิล อัลมอนด์', origin: 'เชียงราย และน่าน', process: 'Honey', variety: 'คาติมอร์ คาทูร์รา', altitude: '1,200 ม.', roast: 3, p200: 300, p500: 690, status: 'order', when: '3 วัน', about: 'เบลนด์สมดุลจากสองจังหวัด หวานคาราเมลนำ มีความเปรี้ยวบาง ๆ แบบแอปเปิล ชงได้ทั้งดริปและเอสเปรสโซ' },
      { slug: 'khanom-na-tao', taste: 'khem', name: 'ขนมหน้าเตา', notes: 'ขนมปังปิ้ง เนย วอลนัต', origin: 'น่าน', process: 'Honey', variety: 'คาทูร์รา', altitude: '1,100 ม.', roast: 4, p200: 270, p500: 620, status: 'order', when: '3 วัน', about: 'หอมเหมือนขนมปังเพิ่งออกจากเตา เนื้อหนา ขมกำลังดี เหมาะกับลาเตและมอคค่าพอท' },
      { slug: 'khuen-duean-muet', taste: 'khem', name: 'คืนเดือนมืด', notes: 'ดาร์กช็อกโกแลต กากน้ำตาล เปลือกไม้', origin: 'เชียงราย', process: 'Washed', variety: 'คาติมอร์', altitude: '1,150 ม.', roast: 5, p200: 260, p500: 600, status: 'order', when: '3 วัน', about: 'คั่วเข้ม เนื้อหนัก แทบไม่เปรี้ยว สำหรับกาแฟเย็นและคนที่ชอบรสเข้มตรงไปตรงมา' },
      { slug: 'rai-plai-na', taste: 'hom', name: 'ไร่ปลายนาฝั่งตะวันตก ล็อตสอง', notes: 'ลิ้นจี่ มะลิ น้ำตาลทราย', origin: 'แม่ฮ่องสอน', process: 'Anaerobic', variety: 'เกอิชา', altitude: '1,500 ม.', roast: 2, p200: 460, p500: 1080, status: 'out', when: '8 ม.ค.', about: 'หมักแบบปิดอากาศจนได้กลิ่นลิ้นจี่และมะลิ หวานใส ตัวบางเบา ผลิตน้อยในแต่ละรอบ' },
    ],
  },
  {
    slug: 'rim-khong', name: 'ริมโขงคั่วมือ', place: 'เลย', shipping: 45,
    tagline: ['โรงคั่วริมน้ำจากเชียงคาน คั่วสัปดาห์ละสองวัน', 'รสสะอาด ดื่มง่าย ชงซ้ำแล้วได้รสเดิม'],
    bag: { type: 'blank', src: 'rim-khong.webp', tone: 'light', area: [27.6, 20.7, 42.8, 44.2] },
    label: { paper: '#fbfdfc', ink: '#0f3a42' },
    logo: 'M3 9c3-3 6-3 9 0s6 3 9 0M3 15c3-3 6-3 9 0s6 3 9 0',
    photos: { hero: 'cupping.webp', heroAlt: 'ชามชิมกาแฟมีไอร้อนในแสงเช้า', heroAt: '60% 62%', story: 'rim-khong-story.webp', storyAlt: 'กระสอบเมล็ดกาแฟดิบในแสงสลัว', storyAt: '70% 60%' },
    feature: 'ruea-chao',
    story: ['คั่ววันอังคารกับวันศุกร์', 'เราคั่วเฉพาะสองวันนี้ เพื่อให้มีเวลาชิมทุกหม้อก่อนแพ็ก ถ้าหม้อไหนรสไม่ตรง เราไม่ส่งออก', 'ทุกตัวใช้ถุงแบบเดียวกัน ต่างกันที่ฉลาก'],
    coffees: [
      { slug: 'nam-khuen', taste: 'cham', name: 'น้ำขึ้น', notes: 'พีช ชาขาว น้ำผึ้ง', origin: 'เลย', process: 'Washed', variety: 'คาติมอร์', altitude: '1,000 ม.', roast: 2, p200: 310, p500: 720, status: 'ready', when: '22 ธ.ค.', about: 'เบาและสะอาด หอมชาขาว มีความหวานของพีชตอนกาแฟเริ่มอุ่น เหมาะกับดริป' },
      { slug: 'hat-sai', taste: 'man', name: 'หาดทราย', notes: 'ถั่วลิสง คาราเมล โกโก้', origin: 'น่าน', process: 'Washed', variety: 'คาติมอร์', altitude: '1,150 ม.', roast: 3, p200: 270, p500: 620, status: 'ready', when: '25 ธ.ค.', about: 'ตัวประจำบ้าน รสกลมกล่อม เปรี้ยวน้อย ชงแบบไหนก็ได้' },
      { slug: 'ruea-chao', taste: 'man', name: 'เรือเช้า', notes: 'ดาร์กช็อกโกแลต ลูกเกด ซินนามอน', origin: 'เชียงใหม่', process: 'Natural', variety: 'คาทูร์รา', altitude: '1,250 ม.', roast: 4, p200: 290, p500: 670, status: 'low', stock: 3, when: '22 ธ.ค.', about: 'เนื้อหนา หวานแบบผลไม้แห้ง เข้ากับนมได้ดี' },
      { slug: 'lom-laeng', taste: 'khem', name: 'ลมแล้ง', notes: 'น้ำตาลไหม้ วอลนัต เครื่องเทศ', origin: 'เลย', process: 'Honey', variety: 'คาติมอร์', altitude: '950 ม.', roast: 5, p200: 250, p500: 580, status: 'order', when: '4 วัน', about: 'คั่วเข้มแต่ไม่ไหม้ ขมนุ่ม เหมาะกับกาแฟเย็น' },
    ],
  },
  {
    slug: 'chet-wan', name: 'โรงคั่วเจ็ดวัน', place: 'กรุงเทพฯ', shipping: 40,
    tagline: ['กาแฟหนึ่งตัวต่อหนึ่งวัน จากโรงคั่วในกรุงเทพฯ', 'วันนี้รู้สึกแบบไหน เลือกถุงของวันนั้น'],
    photos: { hero: 'blue-roastery.webp', heroAlt: 'คนคั่วยืนทำงานหน้าเครื่องคั่ว ผนังสีฟ้า', heroAt: '56% 50%', story: 'chet-wan-story.webp', storyAlt: 'เมล็ดกาแฟคั่วใหม่กำลังถูกกวนในถาดพัก', storyAt: '50% 60%' },
    feature: 'wan-sao',
    story: ['เริ่มจากคำถามว่าวันนี้วันอะไร', 'แต่ละวันอยากดื่มกาแฟไม่เหมือนกัน เราจึงคั่วให้เข้ากับวัน แล้วใช้สีประจำวันบนถุง', 'ตอนนี้มีสี่วัน อีกสามวันกำลังทดลองคั่ว'],
    coffees: [
      { slug: 'wan-chan', taste: 'man', name: 'จันทร์ต้องไหว', notes: 'คาราเมล ส้มเขียวหวาน โกโก้', origin: 'เชียงราย', process: 'Washed', variety: 'คาติมอร์', altitude: '1,200 ม.', roast: 3, p200: 330, p500: 760, status: 'ready', when: '23 ธ.ค.', about: 'สดชื่นพอให้ตื่น หวานพอให้ไม่บ่น ชงดริปหรือเอสเปรสโซก็ได้', bag: { type: 'printed', src: 'chet-wan-wan-chan.webp', tone: 'mid' } },
      { slug: 'wan-suk', taste: 'cham', name: 'ศุกร์เย็นนี้', notes: 'บลูเบอร์รี องุ่น วานิลลา', origin: 'เชียงใหม่', process: 'Natural', variety: 'ทิปิกา', altitude: '1,400 ม.', roast: 2, p200: 390, p500: 900, status: 'ready', when: '23 ธ.ค.', about: 'ผลไม้ชัด หอมฟุ้ง ทำเป็นกาแฟเย็นแบบดริปแล้วอร่อยมาก', bag: { type: 'printed', src: 'chet-wan-wan-suk.webp', tone: 'mid' } },
      { slug: 'wan-sao', taste: 'hom', name: 'เสาร์ไม่รีบ', notes: 'กุหลาบ ลิ้นจี่ น้ำผึ้ง', origin: 'แม่ฮ่องสอน', process: 'Anaerobic', variety: 'เกอิชา', altitude: '1,500 ม.', roast: 1, p200: 480, p500: 1120, status: 'low', stock: 5, when: '23 ธ.ค.', about: 'ค่อย ๆ ดื่มแล้วรสเปลี่ยนไปเรื่อย ๆ เหมาะกับเช้าที่มีเวลา', bag: { type: 'printed', src: 'chet-wan-wan-sao.webp', tone: 'dark' } },
      { slug: 'wan-athit', taste: 'man', name: 'อาทิตย์ตื่นสาย', notes: 'ช็อกโกแลตนม อัลมอนด์ เนย', origin: 'น่าน', process: 'Honey', variety: 'คาทูร์รา', altitude: '1,100 ม.', roast: 4, p200: 300, p500: 690, status: 'order', when: '3 วัน', about: 'หนานุ่ม หวานถั่ว ดื่มกับขนมปังปิ้งมื้อสายได้พอดี', bag: { type: 'printed', src: 'chet-wan-wan-athit.webp', tone: 'mid' } },
    ],
  },
];
