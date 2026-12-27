// สร้างหน้า static จากข้อมูลใน shops.mjs: node tools/build.mjs
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { shops, grinds, tastes, spotlight, events } from './shops.mjs';
import { demo, identity, reviews } from './trust.mjs';
const here = dirname(fileURLToPath(import.meta.url));
const out = process.env.OUT || join(here, '..', 'site');
let shop, coffees;
const baht = n => '฿' + n.toLocaleString('en-US');
const levels = ['', 'คั่วอ่อน', 'คั่วอ่อนค่อนกลาง', 'คั่วกลาง', 'คั่วกลางค่อนเข้ม', 'คั่วเข้ม'];
// ชื่อและข้อความถูกวางใน HTML ตรง ๆ จึงหยุดตั้งแต่ตอนสร้าง ถ้ามีอักขระที่ทำให้หน้าพัง
const clean = (v, at) => { if (typeof v === 'string') { if (/["<>]/.test(v)) throw new Error(`${at}: ห้ามใช้ " < > ให้ใช้ “ ” แทน (${v})`); } else if (v && typeof v === 'object') for (const k in v) clean(v[k], `${at}.${k}`); };
for (const s of shops) clean(s, s.slug);
for (const e of events) clean({ ...e, text: '' }, `events ${e.day}`);
const today = new Date().toLocaleDateString('en-CA', { timeZone: 'Asia/Bangkok' });
const dated = (e, o) => new Date(`${e.day}T00:00:00Z`).toLocaleDateString('th-TH', { timeZone: 'UTC', ...o });
const band = r => (r < 3 ? 'light' : r === 3 ? 'medium' : 'dark');
const status = c => ({ ready: `พร้อมส่ง คั่วเมื่อ ${c.when}`, low: `เหลือ ${c.stock} ถุง คั่วเมื่อ ${c.when}`, order: `คั่วหลังสั่ง ส่งใน ${c.when}`, out: `หมดแล้ว รอบหน้า ${c.when}` })[c.status];
const icon = {
  cart: '<path d="M6 8h12l1 12H5L6 8Z"/><path d="M9 10V7a3 3 0 0 1 6 0v3"/>',
  back: '<path d="M19 12H5M11 6l-6 6 6 6"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  search: '<circle cx="10.5" cy="10.5" r="6"/><path d="m15 15 5 5"/>',
  check: '<circle cx="12" cy="12" r="9"/><path d="m8 12.3 2.8 2.8 5.4-5.9"/>',
  close: '<path d="m6 6 12 12M18 6 6 18"/>',
};
const svg = n => `<svg class="icon" viewBox="0 0 24 24" aria-hidden="true">${icon[n]}</svg>`;
const roast = ['', '#c89b62', '#a87142', '#7e4c2a', '#573320', '#2f1c14'];
const meter = r => `<div class="meter"><svg class="beans" viewBox="0 0 118 20" aria-hidden="true">${[1, 2, 3, 4, 5].map(i => `<g transform="translate(${i * 24 - 13} 10) rotate(-28)"${i === r ? ' class="on"' : ''}><ellipse rx="9.5" ry="6.6" fill="${roast[i]}"/><path d="M-8.6 1C-4-3.2 4 3.2 8.6-1"/></g>`).join('')}</svg><span class="level">${levels[r]}</span></div>`;
// จุดเริ่มสำหรับดริป คั่วอ่อนใช้น้ำร้อนกว่าคั่วเข้ม
const heat = [0, 94, 93, 92, 90, 88];
// ภาษาไทยไม่เว้นวรรคในคำ จึงกันไม่ให้รสหนึ่งคำถูกตัดกลาง
const notes = c => c.notes.split(' ').map(n => `<i class="w">${n.replace(/^(ดาร์ก)(?=.)/, "$1</i><wbr><i class=\"w\">")}</i>`).join(' ');
const labelDate = c => (c.status === 'ready' || c.status === 'low' ? `คั่ว ${c.when}` : c.status === 'order' ? 'คั่วหลังสั่ง' : `รอบหน้า ${c.when}`);

/* ถุง: ตรวจข้อมูลก่อนสร้าง เพื่อให้พลาดที่นี่ ไม่ใช่บนหน้าเว็บ */
const system = { kraft: 'mid', white: 'light', black: 'dark' };
const fail = (s, c, why) => { throw new Error(`${s.name} / ${c.name}: ${why}`); };
const lum = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16) / 255).map(v => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4)).reduce((n, v, i) => n + v * [0.2126, 0.7152, 0.0722][i], 0);
const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((m, n) => n - m); return (x + 0.05) / (y + 0.05); };
function resolveBag(s, c) {
  if (!tastes.some(t => t.id === c.taste)) fail(s, c, `ไม่รู้จักรส ${c.taste}`);
  const b = c.bag || s.bag;
  if (!b) fail(s, c, 'ยังไม่ได้กำหนดถุง');
  if (b.type === 'printed' && !c.bag) fail(s, c, 'ถุง printed ต้องตั้งแยกกาแฟแต่ละตัว');
  if (!['system', 'blank', 'printed'].includes(b.type)) fail(s, c, `ไม่รู้จักถุงแบบ ${b.type}`);
  if (b.type === 'system' && !system[b.color]) fail(s, c, `ไม่มีถุงสี ${b.color}`);
  const src = b.type === 'system' ? `system-${b.color}.webp` : b.src, tone = b.type === 'system' ? system[b.color] : b.tone;
  if (!['light', 'mid', 'dark'].includes(tone)) fail(s, c, 'tone ต้องเป็น light, mid หรือ dark');
  const file = join(here, '..', 'site', 'assets', 'bags', src || '');
  if (!src || !existsSync(file)) fail(s, c, `ไม่พบรูปถุง ${src}`);
  const d = readFileSync(file);
  if (d.toString('latin1', 12, 16) !== 'VP8X' || !(d[20] & 16) || d.readUIntLE(24, 3) !== 719 || d.readUIntLE(27, 3) !== 1215) fail(s, c, `${src} ต้องเป็น WebP พื้นโปร่งใส 720×1216`);
  if (b.type === 'printed') return { src, tone, angle: b.angle };
  const area = b.type === 'system' ? [21, 43, 56, 34] : b.area, l = s.label;
  if (!Array.isArray(area) || area.length !== 4 || area[0] + area[2] > 100 || area[1] + area[3] > 100) fail(s, c, 'area ของฉลากไม่ถูกต้อง');
  if (!l || ratio(l.paper, l.ink) < 4.5) fail(s, c, 'สีฉลากกับตัวหนังสือต้องต่างกันอย่างน้อย 4.5:1');
  return { src, tone, style: `--l:${area[0]}%;--t:${area[1]}%;--w:${area[2]}%;--h:${area[3]}%;--paper:${l.paper};--ink:${l.ink}` };
}
const logo = () => (shop.logo ? `<svg viewBox="0 0 24 24"><path d="${shop.logo}"/></svg>` : '');
const bag = (c, root, eager) => { const b = resolveBag(shop, c); return `<span class="bag" data-bag="${c.slug}" data-tone="${b.tone}"${b.angle ? ' data-angle' : ''}><img src="${root}assets/bags/${b.src}" width="720" height="1216" alt=""${eager ? ' fetchpriority="high"' : ' loading="lazy"'}>${b.style ? `<span class="label" style="${b.style}" aria-hidden="true"><b>${c.name}</b><span>${notes(c)}</span><span class="row"><span class="by">${logo()}${shop.name}</span><span>${labelDate(c)}</span></span></span>` : ''}</span>`; };
const add = (c, big) => c.status === 'out'
  ? `<button class="btn" type="button" disabled>หมดชั่วคราว</button>`
  : `<button class="btn" type="button" data-add="${c.slug}" aria-label="${big ? 'ใส่ตะกร้า' : 'เพิ่ม'} ${c.name} 200 กรัม แบบเมล็ด">${big ? 'ใส่ตะกร้า' : 'เพิ่ม'}</button>`;

/* หัวเว็บชุดเดียวทุกหน้า: at = เมนูที่กำลังอยู่ */
const menu = [['coffees', 'coffees.html', 'กาแฟ'], ['roasters', 'roasters.html', 'โรงคั่ว'], ['process', 'index.html#process', 'Process'], ['brew', 'index.html#brew', 'วิธีชง']];
const header = ({ root, home, back, at, exact }) => `<header class="top" data-top>
${back ? `<a class="round back" href="${home}index.html#coffees" aria-label="กลับไปหน้าร้าน${shop.name}">${svg('back')}</a>` : ''}<p class="brand"><a href="${root}index.html">Coffee Collective</a><small>${shop ? 'ร้านตัวอย่าง' : 'เว็บไซต์ตัวอย่าง'}</small></p>
<nav aria-label="เมนูหลัก">${menu.map(([id, href, text]) => `<a href="${root}${href}"${id === at ? ` aria-current="${exact ? 'page' : 'true'}"` : ''}>${text}</a>`).join('')}</nav>
<form class="search" id="search" role="search" action="${root}coffees.html" data-search><button type="submit" aria-label="ค้นหา">${svg('search')}</button><input type="search" name="q" aria-label="ค้นหากาแฟ" placeholder="ชื่อกาแฟ รส หรือแหล่งปลูก" autocomplete="off" autocapitalize="off" spellcheck="false" enterkeyhint="search" maxlength="60"><div class="hits" data-hits hidden></div></form>
<button class="round toggle" type="button" data-search-toggle aria-expanded="false" aria-controls="search" aria-label="เปิดช่องค้นหา">${svg('search')}${svg('close')}</button>
<a class="round" href="${shop ? `${home}cart.html` : 'carts.html'}" data-cart-link aria-label="ตะกร้า ว่าง">${svg('cart')}<span class="count" data-count hidden></span></a>
</header>`;

// root = ถึง site/, home = ถึงโฟลเดอร์ของร้าน
const page = ({ root, home = '', title, desc, body, cls, back, at, exact }) => `<!DOCTYPE html>
<html lang="th">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<title>${title}</title>
<meta name="description" content="${desc}">
<meta property="og:title" content="${title}">
<meta property="og:description" content="${desc}">
<meta name="robots" content="noindex">
<meta name="theme-color" content="#fffdf9">
<link rel="icon" href="data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 32 32'%3E%3Crect width='32' height='32' rx='9' fill='%2321402f'/%3E%3Cpath d='M9 6h14l-1 20H10Z' fill='%23efe3c8'/%3E%3C/svg%3E">
<style>@media not (prefers-reduced-motion: reduce) { @view-transition { navigation: auto; } }</style>
<script src="${root}assets/arrive.js"></script>
<link rel="stylesheet" href="${root}assets/style.css">
<noscript><style>.search, .toggle, .filters, .find, .found, .write, [data-add], .action [type="submit"] { display: none !important; }</style></noscript>
</head>
<body class="${cls}"${shop ? ` data-shop="${shop.slug}"` : ''}>
<a class="skip" href="#main">ข้ามไปเนื้อหา</a>
${header({ root, home, back, at, exact })}
${cls === 'cart-page' ? '' : '<noscript><p class="note nojs">ค้นหา ตัวกรอง และตะกร้าต้องใช้ JavaScript ระหว่างนี้ยังดูกาแฟและโรงคั่วได้ทุกหน้า</p></noscript>\n'}<main id="main">
${body}
</main>
<footer class="foot">
<p class="wordmark" aria-hidden="true">Coffee Collective</p>
<nav aria-label="โรงคั่ว">${shops.slice(0, 6).map(s => `<a href="${root}${s.slug}/index.html">${s.name}</a>`).join('')}${shops.length > 6 ? `<a href="${root}roasters.html">โรงคั่วทั้งหมด ${shops.length} ร้าน</a>` : ''}</nav>
<p><strong>${shop ? 'ร้านนี้' : 'ทุกร้านในหน้านี้'}เป็นตัวอย่าง</strong> ชื่อร้าน กาแฟ ราคา วันคั่ว ค่าส่ง ตัวตนผู้ขาย รีวิว และเวิร์กช็อปเป็นข้อมูลสมมติ ยังสั่งซื้อจริงไม่ได้ ภาพชั่วคราวจาก <a href="https://www.pexels.com">Pexels</a></p>
</footer>
${shop ? `<div class="bar" data-bar hidden><span data-bar-text></span><a class="btn" href="${home}cart.html">ดูตะกร้า</a></div>` : ''}
<p class="sr" role="status" data-live></p>
<script src="${root}assets/data-all.js"></script>
${shop ? `<script src="${root}assets/data-${shop.slug}.js"></script>` : ''}
<script src="${root}assets/shop.js"></script>
</body>
</html>
`;

const pic = (root, file, at, alt, eager) => `<img src="${root}assets/img/${file}" style="object-position:${at}" alt="${alt}"${eager ? '' : ' loading="lazy"'}>`;
const plate = (c, root, eager) => `<span class="plate f-${c.taste}">${bag(c, root, eager)}</span>`;
const hero = f => `<section class="hero${f ? ` f-${f.taste}` : ' f-wan'}">
<div class="intro"><h1>${shop.name}</h1><p>${shop.tagline.join('<br>')}</p>${proof(shop, '')}</div>
<div class="view">${pic('../', shop.photos.hero, shop.photos.heroAt, shop.photos.heroAlt, true)}</div>
${f ? `<article class="feature"><a class="stand" href="coffee/${f.slug}.html" data-open="${f.slug}"><span class="sr">ดูรายละเอียด ${f.name}</span>${bag(f, '../', true)}</a>
<div class="panel"><h2><a href="coffee/${f.slug}.html" data-open="${f.slug}">${f.name}</a></h2><p class="notes">${notes(f)}</p>${meter(f.roast)}<div class="line"><p class="price">${baht(f.p200)}<small>200 กรัม</small></p>${add(f, true)}</div></div></article>` : ''}
</section>`;
const item = c => `<li class="item${c.status === 'out' ? ' is-out' : ''}" data-band="${band(c.roast)}" data-ready="${c.status === 'ready' || c.status === 'low'}">
<a class="stand" href="coffee/${c.slug}.html" data-open="${c.slug}" tabindex="-1" aria-hidden="true">${plate(c, '../')}</a>
<div class="info"><h3><a href="coffee/${c.slug}.html" data-open="${c.slug}">${c.name}</a></h3><p class="notes">${notes(c)}</p>${meter(c.roast)}<p class="status">${status(c)}</p><div class="line"><p class="price">${baht(c.p200)}<small>200 กรัม</small></p>${add(c)}</div></div></li>`;
const radio = (name, v, text, on) => `<label class="chip"><input type="radio" name="${name}" value="${v}"${on ? ' checked' : ''}><span>${text}</span></label>`;
const home = () => `${hero(coffees.find(c => c.slug === shop.feature) || coffees[0])}
<section class="shelf" id="coffees" aria-labelledby="h-all">
<div class="head"><h2 id="h-all">กาแฟทั้งหมด</h2>
${coffees.length ? `<form class="filters" data-filters><fieldset><legend class="sr">ระดับคั่ว</legend>${radio('band', 'all', 'ทุกระดับ', true)}${radio('band', 'light', 'คั่วอ่อน')}${radio('band', 'medium', 'คั่วกลาง')}${radio('band', 'dark', 'คั่วเข้ม')}</fieldset><label class="chip"><input type="checkbox" name="ready"><span>พร้อมส่ง</span></label></form>` : ''}</div>
${coffees.length ? `<ul class="items" data-items>
${coffees.map(item).join('\n')}
</ul>
<div class="empty" data-none hidden><h3>ยังไม่มีกาแฟที่ตรงกับตัวกรองนี้</h3><p>ลองดูทุกระดับคั่ว หรือรวมตัวที่คั่วหลังสั่งด้วย</p><button class="btn quiet" type="button" data-reset>ล้างตัวกรอง</button></div>` : `<div class="empty"><h3>ร้านยังไม่มีกาแฟวางขาย</h3><p>โรงคั่วกำลังเตรียมรอบใหม่ กลับมาดูอีกครั้งได้ที่ลิงก์เดิม</p></div>`}
</section>
<section class="story" aria-labelledby="h-story">${pic('../', shop.photos.story, shop.photos.storyAt, shop.photos.storyAlt)}
<div><h2 id="h-story">${shop.story[0]}</h2>${shop.story.slice(1).map(t => `<p>${t}</p>`).join('')}</div></section>
${who(shop)}
${reviewPart(shop)}
<section class="terms" aria-labelledby="h-terms"><h2 id="h-terms">ก่อนสั่ง</h2><dl>
<div><dt>ค่าส่ง</dt><dd>${baht(shop.shipping)} ต่อออเดอร์ โรงคั่วแพ็กและส่งเอง</dd></div>
<div><dt>ระยะเวลา</dt><dd>ตัวที่พร้อมส่งและตัวที่คั่วหลังสั่งใช้เวลาไม่เท่ากัน ดูได้ที่กาแฟแต่ละตัว</dd></div>
<div><dt>ถ้าของไม่ถึง</dt><dd>Coffee Collective กำลังจัดทำขั้นตอนแจ้งปัญหา ซึ่งจะใช้กับผู้ซื้อทุกคนเท่ากัน</dd></div>
</dl></section>`;

// คำขยายรส: tooltip วาดด้วย shop.js จาก data-tip ส่วน span ที่ซ่อนไว้ให้โปรแกรมอ่านหน้าจอ
const meaning = t => `<span id="t-${t.id}" hidden>${t.gloss}</span>`;
const tasteChips = () => tastes.map(t => `<label class="chip f-${t.id}" data-tip="${t.gloss}"><input type="radio" name="taste" value="${t.id}" aria-describedby="t-${t.id}"><span><i class="dot f-${t.id}"></i>${t.word}</span></label>${meaning(t)}`).join('');
const tasteOf = c => tastes.find(t => t.id === c.taste);
const detail = (c, i) => {
  const next = [1, 2, 3].map(k => coffees[(i + k) % coffees.length]);
  const spec = [['แหล่งปลูก', c.origin], ['Process', c.process], ['สายพันธุ์', c.variety], ['ความสูง', c.altitude], ['เริ่มดริป', `กาแฟ 15 กรัม น้ำ 240 กรัม ${heat[c.roast]}°C`]];
  return `<article class="detail"><div class="stage f-${c.taste}">${bag(c, '../../', true)}<p class="taste"><button type="button" data-tip="${tasteOf(c).gloss}" data-side="below" aria-describedby="t-${c.taste}">${tasteOf(c).word}</button>${meaning(tasteOf(c))}</p></div>
<form class="buy" data-buy="${c.slug}"><h1>${c.name}</h1><p class="notes">${notes(c)}</p>${meter(c.roast)}<p class="about">${c.about}</p>
${c.status === 'out' ? '' : `<fieldset><legend>ขนาด</legend><div class="chips">${radio('size', '200', `200 กรัม ${baht(c.p200)}`, true)}${radio('size', '500', `500 กรัม ${baht(c.p500)}`)}</div></fieldset>
<fieldset><legend>การบด</legend><div class="chips">${grinds.map((g, k) => radio('grind', g, g, !k)).join('')}</div></fieldset>`}
<p class="status">${status(c)}<br>ค่าส่ง ${baht(shop.shipping)} ต่อออเดอร์</p>
<div class="seller"><p>ขายและส่งโดย <a href="../index.html">${shop.name}</a> ${shop.place}</p>${proof(shop, '../index.html')}</div>
<dl class="spec">${spec.map(([k, v]) => `<div><dt>${k}</dt><dd>${v}</dd></div>`).join('')}</dl>
<div class="action"><p class="price" data-price>${baht(c.p200)}</p>${c.status === 'out' ? '<button class="btn" type="button" disabled>หมดชั่วคราว</button>' : '<button class="btn" type="submit">ใส่ตะกร้า</button>'}</div></form></article>
<section class="more" aria-labelledby="h-more"><h2 id="h-more">กาแฟตัวอื่นของร้าน</h2><ul>${next.map(n => `<li><a href="${n.slug}.html" data-open="${n.slug}">${plate(n, '../../')}<span><b>${n.name}</b><span>${notes(n)}</span></span></a></li>`).join('')}</ul></section>`;
};
const cart = () => `<section class="cart" aria-labelledby="h-cart"><h1 id="h-cart">ตะกร้า ${shop.name}</h1><noscript><p>ตะกร้าต้องใช้ JavaScript</p></noscript>
<ul data-lines></ul>
<div class="sum" data-sum hidden><dl><div><dt>ค่ากาแฟ</dt><dd data-sub></dd></div><div><dt>ค่าส่ง</dt><dd>${baht(shop.shipping)}</dd></div><div class="total"><dt>รวม</dt><dd data-total></dd></div></dl>
<div class="seller"><p>ผู้ขาย ${identity[shop.slug].legal}</p>${proof(shop, 'index.html')}</div>
<div class="note"><h2>ยังสั่งซื้อไม่ได้</h2><p>นี่คือตะกร้าตัวอย่าง ยังไม่มีการรับเงินหรือส่งสินค้าจริง</p></div><a class="btn quiet" href="index.html#coffees">เลือกกาแฟต่อ</a></div>
<div class="others" data-others hidden><h2>ยังมีของในร้านอื่น</h2><div data-other-list></div></div>
<div class="empty" data-empty hidden><h2>ยังไม่มีกาแฟในตะกร้า</h2><p>เลือกจากระดับคั่วหรือรสที่ชอบ</p><a class="btn" href="index.html#coffees">ดูกาแฟทั้งหมด</a></div></section>`;

/* ตัวตนและรีวิวของโรงคั่ว: ข้อมูลอยู่ใน trust.mjs ตรวจครบก่อนสร้างหน้า */
const aspects = [['taste', 'รสตรงกับที่บอก'], ['pack', 'การแพ็ก'], ['time', 'ส่งตรงเวลา']];
const enough = 3; // น้อยกว่านี้ไม่สรุปเป็นคะแนน เพราะรีวิวเดียวทำให้ตัวเลขแกว่งเกินไป
const isDay = d => /^\d{4}-\d\d-\d\d$/.test(d) && !isNaN(new Date(d)) && d <= today;
const longDay = d => dated({ day: d }, { day: 'numeric', month: 'short', year: 'numeric' });
const mean = (list, k) => (list.reduce((n, r) => n + r[k], 0) / list.length).toFixed(1);
for (const s of shops) {
  const v = identity[s.slug], list = reviews[s.slug] || [], stop = why => { throw new Error(`trust.mjs / ${s.name}: ${why}`); };
  if (!v) stop('ยังไม่มีข้อมูลตัวตน ร้านที่ยังไม่ตรวจขึ้นเว็บไม่ได้');
  clean(v, `identity.${s.slug}`); clean(list, `reviews.${s.slug}`);
  if (!['company', 'person'].includes(v.kind) || !v.legal || !v.address) stop('ต้องมี kind, legal และ address');
  if (v.kind === 'company' ? !/^\d{13}$/.test(v.reg || '') : v.reg) stop('นิติบุคคลต้องมีเลขทะเบียน 13 หลัก ส่วนบุคคลธรรมดาห้ามใส่เลขบัตร');
  if (!isDay(v.checked)) stop('checked ต้องเป็นวันที่ตรวจแล้ว และไม่เป็นวันในอนาคต');
  if (!v.social?.length) stop('ต้องมีช่องทางโซเชียลอย่างน้อยหนึ่งช่องทาง');
  for (const a of v.social) if (!a.on || !a.name || (a.url ? !/^https:\/\//.test(a.url) : !demo)) stop('โซเชียลต้องมี on, name และ url แบบ https');
  if (!demo && JSON.stringify([v, list]).includes('ตัวอย่าง')) stop('ปิด demo แล้ว แต่ยังมีข้อมูลตัวอย่างค้างอยู่');
  for (const r of list) {
    if (!r.by || !r.text || !isDay(r.day)) stop('รีวิวต้องมี by, text และ day ที่ไม่เป็นวันในอนาคต');
    if (!s.coffees.some(c => c.slug === r.coffee)) stop(`รีวิวอ้างกาแฟที่ไม่มี ${r.coffee}`);
    if (['all', ...aspects.map(a => a[0])].some(k => !Number.isInteger(r[k]) || r[k] < 1 || r[k] > 5)) stop('คะแนนรีวิวต้องเป็น 1–5');
  }
}
const reviewsOf = s => [...(reviews[s.slug] || [])].sort((a, b) => b.day.localeCompare(a.day));
const sample = demo ? ' (ตัวอย่าง)' : '';
const verified = `${svg('check')}<span>ตรวจตัวตนแล้ว${sample}</span>`;
const scoreText = s => { const l = reviewsOf(s); return !l.length ? 'ยังไม่มีรีวิว' : l.length < enough ? `${l.length} รีวิว` : `${mean(l, 'all')} จาก 5 (${l.length} รีวิว)`; };
const proof = (s, href) => `<p class="proof"><a href="${href}#who">${verified}</a><a href="${href}#reviews">${scoreText(s)}</a></p>`;
const person = v => (v.kind === 'company' ? 'นิติบุคคล' : 'เจ้าของ');
const who = s => {
  const v = identity[s.slug], row = (k, val, how) => `<div><dt>${k}</dt><dd>${val}<small>${how}</small></dd></div>`;
  return `<section class="who-is" id="who" aria-labelledby="h-who"><div class="vouch"><h2 id="h-who">ใครอยู่หลังร้านนี้</h2><p class="stamp">${verified}</p><p>ตรวจล่าสุด ${longDay(v.checked)}</p><p>การตรวจนี้ยืนยันว่าร้านมีตัวตนและติดต่อได้ ไม่ใช่การรับประกันสินค้าหรือการส่งของ</p>${demo ? '<p class="note">ชื่อ ที่ตั้ง และบัญชีในส่วนนี้เป็นข้อมูลสมมติ ยังไม่มีการตรวจจริง</p>' : ''}</div>
<dl>${row(person(v), v.legal, v.kind === 'company' ? `เลขทะเบียน ${v.reg} เทียบกับหนังสือรับรองบริษัท` : 'เทียบกับบัตรประชาชนของเจ้าของ')}${row('ที่ตั้งโรงคั่ว', demo ? v.address : `<a href="https://www.google.com/maps/search/?api=1&amp;query=${encodeURIComponent(v.address)}" rel="noopener">${v.address}</a>`, 'เทียบกับเอกสารและภาพสถานที่')}${row('ช่องทางของร้าน', v.social.map(a => `<span class="channel">${a.on} ${a.url && !demo ? `<a href="${a.url}" rel="noopener">${a.name}</a>` : `<b>${a.name}</b>`}</span>`).join(''), 'ตรวจแล้วว่าร้านเป็นเจ้าของบัญชี')}</dl></section>`;
};
const reviewItem = (s, r) => `<li data-score="${r.all}"><p class="mark"><b>${r.all}</b> จาก 5</p><div><h3>${s.coffees.find(c => c.slug === r.coffee).name}</h3><p>${r.text}</p><p class="by-line">${r.by} <span class="w">${longDay(r.day)}</span></p>${r.reply ? `<div class="reply"><b>${s.name}ตอบ</b><p>${r.reply}</p></div>` : ''}</div></li>`;
const scale = (name, label) => `<fieldset><legend>${label}</legend><div class="chips">${[1, 2, 3, 4, 5].map(n => `<label class="chip"><input type="radio" name="${name}" value="${n}" required><span>${n}${name !== 'all' ? '' : n === 1 ? ' แย่' : n === 5 ? ' ดีมาก' : ''}</span></label>`).join('')}</div></fieldset>`;
const reviewPart = s => {
  const l = reviewsOf(s), count = n => l.filter(r => r.all === n).length;
  return `<section class="reviews" id="reviews" aria-labelledby="h-reviews"><div class="score"><h2 id="h-reviews">คนที่สั่งแล้วว่าอย่างไร</h2>
${l.length >= enough ? `<p class="avg"><b>${mean(l, 'all')}</b> จาก 5 <span class="w">${l.length} รีวิว${sample}</span></p>
<ul class="bars">${[5, 4, 3, 2, 1].map(n => `<li><span>${n}<span class="sr"> คะแนน</span></span><i><i style="width:${(count(n) / l.length) * 100}%"></i></i><span>${count(n)}<span class="sr"> รีวิว</span></span></li>`).join('')}</ul>
<dl>${aspects.map(([k, t]) => `<div><dt>${t}</dt><dd>${mean(l, k)}</dd></div>`).join('')}</dl>` : `<p class="few">${l.length ? `มี ${l.length} รีวิว${sample} ยังน้อยเกินกว่าจะสรุปเป็นคะแนน` : 'ยังไม่มีรีวิว'} จะแสดงคะแนนเมื่อครบ ${enough} รีวิว</p>`}
<p class="rule">รีวิวได้เฉพาะคนที่ได้รับของแล้ว ออเดอร์ละหนึ่งครั้ง ร้านลบรีวิวไม่ได้ แต่ตอบได้</p></div>
<div class="voices">${l.length >= enough ? `<form class="filters" data-voices><fieldset><legend class="sr">กรองรีวิวตามคะแนน</legend>${radio('score', 'all', 'ทั้งหมด', true)}${radio('score', 'high', '4–5 คะแนน')}${radio('score', 'low', '1–3 คะแนน')}</fieldset></form>` : ''}
<div data-mine></div><ul class="voice-list" data-voice-list>${l.map(r => reviewItem(s, r)).join('')}</ul><p class="none" data-no-voice hidden>ยังไม่มีรีวิวในช่วงคะแนนนี้</p>
${demo && s.coffees.length ? `<details class="write" data-write><summary class="btn quiet">ลองเขียนรีวิว</summary><form data-review><p class="note">ฟอร์มทดลอง รีวิวเก็บไว้ในเครื่องนี้ คนอื่นไม่เห็น และไม่นับในคะแนนของร้าน</p>
<label class="pickone"><span>กาแฟที่สั่ง</span><select name="coffee">${s.coffees.map(c => `<option value="${c.slug}">${c.name}</option>`).join('')}</select></label>
${scale('all', 'ภาพรวม')}${aspects.map(([k, t]) => scale(k, t)).join('')}
<label class="tell"><span>เล่าให้คนอื่นฟัง</span><textarea name="text" rows="4" maxlength="500" required></textarea></label><button class="btn" type="submit">บันทึกรีวิวทดลอง</button></form></details>` : ''}</div></section>`;
};

/* หน้าแรก: เลือกจากรส ไม่ใช่จากราคา */
const as = (s, fn) => { shop = s; const h = fn(); shop = null; return h; };
const everything = shops.flatMap(s => s.coffees.map(c => ({ s, c })));
const trio = t => {
  const all = everything.filter(x => x.c.taste === t.id).sort((a, b) => (a.c.status === 'out') - (b.c.status === 'out'));
  const first = all.filter((x, i) => all.findIndex(y => y.s === x.s) === i);
  return [...first, ...all.filter(x => !first.includes(x))].slice(0, 3);
};
const set = (t, i) => `<div class="set f-${t.id}"><p class="gloss"><a href="coffees.html?taste=${t.id}">ดูทั้งหมด ${everything.filter(x => x.c.taste === t.id).length} ตัว<span class="sr"> รส${t.word}</span></a></p><ul>${trio(t).map(({ s, c }) => as(s, () => `<li><a href="${s.slug}/coffee/${c.slug}.html" data-open="${c.slug}">${bag(c, '', !i)}<span class="cap"><b>${c.name}</b><span>${s.name}${c.status === 'out' ? ' (หมด)' : ''}</span><span class="n">${notes(c)}</span></span></a></li>`)).join('')}</ul></div>`;
const cherry = { skin: '<circle r="44" fill="#50352f"/><circle r="39" fill="#f0a06a"/>', honey: '<circle r="30" fill="#f0a06a"/>', seed: '<circle r="24" fill="#fffdf9"/><ellipse rx="13" ry="19" fill="#40543a"/><path d="M1-18C-6-6 7 6-1 18" fill="none" stroke="#fffdf9" stroke-width="1.6"/>', gone: r => `<circle r="${r}" fill="none" stroke="#50352f" stroke-width="1" stroke-dasharray="2 5"/>` };
const steps = [
  ['Washed', 'ล้างเนื้อผลไม้ออกก่อนตาก รสใสสะอาด เห็นความต่างของแหล่งปลูกชัด', cherry.gone(44) + cherry.gone(30) + cherry.seed, 'doi-chao-daeng'],
  ['Honey', 'ปอกเปลือกแล้วเหลือเมือกหวานไว้ตอนตาก ได้ความหวานและเนื้อสัมผัสเพิ่ม', cherry.gone(44) + cherry.honey + cherry.seed, 'mek-sam-chan'],
  ['Natural', 'ตากทั้งผล เมล็ดอยู่กับเนื้อผลไม้จนแห้ง กลิ่นผลไม้สุกชัด หวานฉ่ำ', cherry.skin + cherry.seed, 'lom-nao-raek'],
  ['Anaerobic', 'หมักในถังปิดไม่ให้อากาศเข้าก่อนตาก กลิ่นจัดและแปลกกว่าแบบอื่น', `<rect x="-56" y="-56" width="112" height="112" rx="10" fill="#b9c7af"/><path d="M-22-62h44" stroke="#50352f" stroke-width="5"/>${cherry.skin}${cherry.seed}`, 'wan-sao'],
];
/* โรงคั่ว: หน้าแรกเล่าเรื่องร้านเดียว ที่เหลือเป็นแถวซึ่งเพิ่มได้ไม่จำกัด */
const tasteList = s => tastes.filter(t => s.coffees.some(c => c.taste === t.id));
const roomRow = (s, H) => `<li class="room" data-taste="${tasteList(s).map(t => t.id).join('|')}" data-place="${s.place}">${pic('', s.photos.hero, s.photos.heroAt, '')}<div><${H}><a href="${s.slug}/index.html">${s.name}</a></${H}><p>${s.place}</p><p class="proof">${verified}<span>${scoreText(s)}</span></p></div><p class="has">${tasteList(s).map(t => `<span class="w"><i class="dot f-${t.id}"></i>${t.word}</span>`).join(' ')}</p><p class="amount">${s.coffees.length ? `กาแฟ ${s.coffees.length} ตัว` : 'กำลังเตรียมรอบใหม่'}</p></li>`;
const star = shops.find(s => s.slug === spotlight);
if (!star) throw new Error(`spotlight: ไม่พบร้าน ${spotlight}`);
const spread = s => { const f = s.coffees.find(c => c.slug === s.feature) || s.coffees[0]; return `<article class="spread"><div class="shot">${pic('', s.photos.hero, s.photos.heroAt, s.photos.heroAlt)}</div><a class="side f-${f.taste}" href="${s.slug}/coffee/${f.slug}.html" data-open="${f.slug}"><span class="sr">ดู ${f.name}</span>${as(s, () => bag(f, ''))}</a>
<div class="words-of"><h3>${s.story[0]}</h3><p class="who">${s.name} ${s.place}</p></div><div class="body"><p>${s.story[1]}</p><a class="go" href="${s.slug}/index.html">เข้าร้าน${s.name}</a></div></article>`; };
/* เวิร์กช็อปและงานกาแฟ: หน้าเว็บตัดงานที่ผ่านแล้วออกอีกชั้นใน shop.js */
const coming = events.map(e => {
  const s = shops.find(x => x.slug === e.shop);
  if (!s) throw new Error(`งาน ${e.name}: ไม่พบร้าน ${e.shop}`);
  if (!/^\d{4}-\d\d-\d\d$/.test(e.day) || isNaN(new Date(e.day))) throw new Error(`งาน ${e.name}: day ต้องเป็น ปี-เดือน-วัน`);
  return { ...e, s };
}).filter(e => e.day >= today).sort((a, b) => a.day.localeCompare(b.day)).slice(0, 3);
const eventItem = e => `<li data-day="${e.day}"><time datetime="${e.day}"><b>${dated(e, { day: 'numeric' })}</b> <span>${dated(e, { month: 'short' })}<br>${dated(e, { weekday: 'long' })}</span></time>
<div><h3>${e.name}</h3><p>${e.text}</p><p class="when">${e.ad ? '<strong>โฆษณา</strong> ' : ''}${e.s.name} <span class="w">${e.s.place}</span><br><span class="w">${e.time}</span> <span class="w">รับ ${e.seats} คน</span></p><a class="btn" href="${e.book || `${e.s.slug}/index.html`}">${e.book ? `จองที่นั่ง<span class="sr"> ${e.name}</span>` : `เข้าร้าน${e.s.name}`}</a></div></li>`;
const eventPart = () => (coming.length ? `<section class="events" id="events" aria-labelledby="h-events" data-events><div class="shot">${pic('', 'cupping-table.webp', '0% 62%', 'หลายคนถือช้อนชิมกาแฟจากชามบนโต๊ะเดียวกัน')}</div>
<div class="agenda"><h2 id="h-events"><span class="w">มาชิม</span> <span class="w">มาชงกับคนคั่ว</span></h2><p class="lede">เวิร์กช็อปและงานกาแฟที่กำลังจะถึง ตอนนี้เป็นงานตัวอย่าง ยังจองจริงไม่ได้</p>
<ol>${coming.map(eventItem).join('\n')}</ol></div></section>
` : '');
const overview = () => `<section class="tastes" aria-labelledby="h-taste">
<div class="pick"><h1 id="h-taste">วันนี้อยากได้กาแฟรสไหน</h1>
<fieldset class="words"><legend class="sr">เลือกรส</legend>${tastes.map((t, i) => `<label class="word" data-tip="${t.gloss}" data-side="right"><input type="radio" name="taste" value="${t.id}" aria-describedby="t-${t.id}"${i ? '' : ' checked'}><span>${t.word}</span></label>${meaning(t)}`).join('')}</fieldset></div>
${tastes.map(set).join('\n')}
</section>
<section class="roasters" id="roasters" aria-labelledby="h-roasters"><h2 id="h-roasters">กาแฟทุกถุงมีคนคั่ว</h2>
${spread(star)}
<ul class="rooms">${shops.filter(s => s !== star).slice(0, 5).map(s => roomRow(s, 'h3')).join('')}</ul>
<a class="btn quiet all-rooms" href="roasters.html">ดูโรงคั่วทั้งหมด ${shops.length} ร้าน</a>
</section>
${eventPart()}<section class="process" id="process" aria-labelledby="h-process"><div class="lead"><h2 id="h-process">Process เปลี่ยนรสอย่างไร</h2><p>เมล็ดกาแฟคือเมล็ดของผลไม้ ส่วนที่เหลืออยู่รอบเมล็ดตอนตากคือสิ่งที่ทำให้รสต่างกัน</p></div>
<ol>${steps.map(([n, text, art, slug]) => { const { s, c } = everything.find(x => x.c.slug === slug); return `<li><svg viewBox="-66 -66 132 132" aria-hidden="true">${art}</svg><h3>${n}</h3><p>${text}</p><a class="go" href="${s.slug}/coffee/${c.slug}.html">ลอง ${c.name}</a></li>`; }).join('')}</ol></section>
<section class="brew" id="brew" aria-labelledby="h-brew"><div class="shot">${pic('', 'pour-over.webp', '50% 50%', 'มือกำลังรินน้ำร้อนลงดริปเปอร์บนโต๊ะไม้สีอ่อน')}</div>
<div class="recipe"><h2 id="h-brew">เริ่มชงจากตรงนี้</h2><p class="big">กาแฟ 15 กรัม น้ำ 240 กรัม ร้อน 92 องศา ใช้เวลาราว 3 นาที</p><dl><div><dt>เปรี้ยวแหลมไป</dt><dd>บดละเอียดขึ้น หรือใช้น้ำร้อนขึ้น</dd></div><div><dt>ขมไป</dt><dd>บดหยาบขึ้น หรือใช้น้ำเย็นลง</dd></div><div><dt>จางไป</dt><dd>เพิ่มกาแฟทีละ 1 กรัม</dd></div></dl></div></section>`;

/* กาแฟทุกโรงคั่ว: สลับร้านให้ทุกร้านได้พื้นที่เท่ากัน ของหมดไปท้าย ไม่เรียงตามราคา */
const mixed = () => {
  const rows = [];
  for (let i = 0; i < Math.max(...shops.map(s => s.coffees.length)); i++) for (const s of shops) if (s.coffees[i]) rows.push({ s, c: s.coffees[i] });
  return rows.sort((a, b) => (a.c.status === 'out') - (b.c.status === 'out'));
};
const places = c => c.origin.split(/\s*และ\s*/);
const pickOne = (name, label, all, opts) => `<label class="pickone"><span>${label}</span><select name="${name}"><option value="all">${all}</option>${opts.map(([v, t]) => `<option value="${v}">${t}</option>`).join('')}</select></label>`;
const same = list => [...new Set(list)].sort((a, b) => a.localeCompare(b, 'th')).map(v => [v, v]);
const catalog = () => `<section class="catalog-page" aria-labelledby="h-catalog"><h1 id="h-catalog">กาแฟทั้งหมด</h1><p>จากทุกโรงคั่ว เริ่มจากรสที่ชอบ แล้วค่อยเลือกให้แคบลง</p>
<form class="find" data-find><fieldset><legend class="sr">รส</legend><div class="chips">${radio('taste', 'all', 'ทุกรส', true)}${tasteChips()}</div></fieldset>
<div class="narrow">${pickOne('band', 'ระดับคั่ว', 'ทุกระดับ', [['light', 'คั่วอ่อน'], ['medium', 'คั่วกลาง'], ['dark', 'คั่วเข้ม']])}${pickOne('process', 'Process', 'ทุกแบบ', same(everything.map(x => x.c.process)))}${pickOne('origin', 'แหล่งปลูก', 'ทุกจังหวัด', same(everything.flatMap(x => places(x.c))))}<label class="chip tick"><input type="checkbox" name="ready"><span>พร้อมส่ง</span></label></div></form>
<p class="found"><span data-found>${everything.length} ตัว</span> <button type="button" data-clear hidden>ล้างตัวกรอง</button></p>
<ul class="items" data-all>${mixed().map(({ s, c }) => as(s, () => { const href = `${s.slug}/coffee/${c.slug}.html`; return `<li class="item${c.status === 'out' ? ' is-out' : ''}" data-taste="${c.taste}" data-band="${band(c.roast)}" data-process="${c.process}" data-origin="${places(c).join('|')}" data-ready="${c.status === 'ready' || c.status === 'low'}"><a class="stand" href="${href}" data-open="${c.slug}" tabindex="-1" aria-hidden="true">${plate(c, '')}</a><div class="info"><h2><a href="${href}" data-open="${c.slug}">${c.name}</a></h2><p>${s.name}</p><p class="notes">${notes(c)}</p>${meter(c.roast)}<p class="status">${status(c)}</p><p class="cost">${baht(c.p200)} <small>200 กรัม</small></p></div></li>`; })).join('')}</ul>
<div class="empty" data-none-all hidden><h2 data-none-title>ยังไม่มีกาแฟที่ตรงทุกข้อ</h2><p data-none-text>ลองเอาตัวกรองออกสักข้อ เช่น แหล่งปลูกหรือ Process</p><button class="btn quiet" type="button" data-clear>ล้างตัวกรอง</button></div></section>`;
const roasters = () => `<section class="catalog-page rooms-page" aria-labelledby="h-rooms"><h1 id="h-rooms">โรงคั่วทั้งหมด</h1><p>เรียงตามตัวอักษร เลือกดูจากรสที่ร้านมีหรือจังหวัดที่ร้านอยู่</p>
<form class="find" data-rooms><fieldset><legend class="sr">รสที่ร้านมี</legend><div class="chips">${radio('taste', 'all', 'ทุกรส', true)}${tasteChips()}</div></fieldset><div class="narrow">${pickOne('place', 'จังหวัด', 'ทุกจังหวัด', same(shops.map(s => s.place)))}</div></form>
<p class="found"><span data-found>${shops.length} ร้าน</span> <button type="button" data-clear hidden>ล้างตัวกรอง</button></p>
<ul class="rooms" data-room-list>${[...shops].sort((a, b) => a.name.localeCompare(b.name, 'th')).map(s => roomRow(s, 'h2')).join('')}</ul>
<div class="empty" data-none-rooms hidden><h2>ยังไม่มีโรงคั่วที่ตรงทั้งสองข้อ</h2><p>ลองดูทุกจังหวัด หรือเปลี่ยนรส</p><button class="btn quiet" type="button" data-clear>ล้างตัวกรอง</button></div></section>`;
const carts = () => `<section class="cart carts" aria-labelledby="h-carts"><h1 id="h-carts">ตะกร้าของคุณ</h1><noscript><p>ตะกร้าต้องใช้ JavaScript</p></noscript>
<div data-has-carts hidden><p>แต่ละโรงคั่วแพ็กและส่งเอง จึงแยกตะกร้าตามร้าน</p><div data-carts></div></div>
<div class="empty" data-no-carts hidden><h2>ยังไม่มีกาแฟในตะกร้า</h2><p>เลือกจากรสที่ชอบได้จากทุกโรงคั่ว</p><a class="btn" href="coffees.html">ดูกาแฟทั้งหมด</a></div></section>`;

const w = (p, s) => { mkdirSync(dirname(join(out, p)), { recursive: true }); writeFileSync(join(out, p), s); };
for (const s of shops) {
  shop = s; coffees = process.env.EMPTY ? [] : s.coffees;
  const at = p => `${s.slug}/${p}`;
  w(at('index.html'), page({ root: '../', cls: 'home', at: 'roasters', title: `${s.name} | Coffee Collective`, desc: `${s.tagline[0]} (ร้านตัวอย่าง)`, body: home() }));
  w(at('cart.html'), page({ root: '../', cls: 'cart-page', back: true, title: `ตะกร้า | ${s.name}`, desc: 'ตะกร้าตัวอย่าง', body: cart() }));
  coffees.forEach((c, i) => w(at(`coffee/${c.slug}.html`), page({ root: '../../', home: '../', cls: 'detail-page', at: 'coffees', back: true, title: `${c.name} | ${s.name}`, desc: `${c.notes} ${levels[c.roast]} ${baht(c.p200)} (สินค้าตัวอย่าง)`, body: detail(c, i) })));
  w(`assets/data-${s.slug}.js`, `window.SHOP=${JSON.stringify({ slug: s.slug, shipping: s.shipping, grinds, coffees: Object.fromEntries(coffees.map(c => [c.slug, { name: c.name, 200: c.p200, 500: c.p500, max: c.status === 'out' ? 0 : c.stock || 10, bag: plate(c, '../') }])) })};\n`);
}
shop = null;
w('index.html', page({ root: '', cls: 'overview', title: 'Coffee Collective | เลือกกาแฟจากรส', desc: 'กาแฟจากโรงคั่วเล็กในไทย เลือกจากรสที่ชอบ (เว็บไซต์ตัวอย่าง)', body: overview() }));
w('coffees.html', page({ root: '', cls: 'catalog', at: 'coffees', exact: true, title: 'กาแฟทั้งหมด | Coffee Collective', desc: 'กาแฟจากทุกโรงคั่ว เลือกตามรส ระดับคั่ว process และแหล่งปลูก (เว็บไซต์ตัวอย่าง)', body: catalog() }));
w('roasters.html', page({ root: '', cls: 'rooms-all', at: 'roasters', exact: true, title: 'โรงคั่วทั้งหมด | Coffee Collective', desc: 'โรงคั่วเล็กในไทย เลือกตามรสและจังหวัด (เว็บไซต์ตัวอย่าง)', body: roasters() }));
w('carts.html', page({ root: '', cls: 'cart-page', title: 'ตะกร้าของคุณ | Coffee Collective', desc: 'ตะกร้าตัวอย่างแยกตามโรงคั่ว', body: carts() }));
// คำที่ค้นเจอ: รวมคำไทยที่คนใช้เรียก process
const alias = { Washed: 'วอช ล้าง เปียก', Honey: 'ฮันนี่ น้ำผึ้ง', Natural: 'เนเชอรัล แนชเชอรัล แห้ง ตากแห้ง', Anaerobic: 'แอนแอโรบิก หมัก' };
const terms = (s, c) => [c.name, s.name, c.notes, tasteOf(c).word, tasteOf(c).find, c.origin, c.process, alias[c.process] || '', c.variety, levels[c.roast]].join(' ');
w('assets/data-all.js', `window.SHOPS=${JSON.stringify(shops.map(s => ({ slug: s.slug, name: s.name, place: s.place, grinds, coffees: Object.fromEntries(s.coffees.map(c => [c.slug, { name: c.name, 200: c.p200, 500: c.p500, max: c.status === 'out' ? 0 : c.stock || 10, notes: c.notes, taste: c.taste, img: resolveBag(s, c).src, find: terms(s, c) }])) })))};\n`);
console.log(shops.map(s => `${s.name}: ${s.coffees.length}`).join('\n'));
