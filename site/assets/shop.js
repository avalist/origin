(function () {
  var S = window.SHOP, $ = function (q, r) { return (r || document).querySelector(q); }, $$ = function (q, r) { return [].slice.call((r || document).querySelectorAll(q)); };
  var baht = function (n) { return '฿' + n.toLocaleString('en-US'); };
  var live = $('[data-live]'), bar = $('[data-bar]'), memory = [];

  /* จำรสที่เลือกไว้ เมื่อย้อนกลับจากหน้ากาแฟ */
  var words = $$('.word input');
  if (words.length) {
    try { var kept = sessionStorage.getItem('cc-taste'); words.forEach(function (w) { if (w.value === kept) w.checked = true; }); } catch (e) {}
    words.forEach(function (w) { w.addEventListener('change', function () {
      try { sessionStorage.setItem('cc-taste', w.value); } catch (e) {}
      live.textContent = $$('.set.f-' + w.value + ' b:not(.label b)').map(function (b) { return b.textContent; }).join(' ');
    }); });
  }

  /* งานที่ผ่านไปแล้วไม่ค้างอยู่บนหน้า (นับวันตามเวลาไทย) */
  var gigs = $('[data-events]');
  if (gigs) {
    var today = new Date(Date.now() + 252e5).toISOString().slice(0, 10);
    $$('[data-day]', gigs).forEach(function (g) { if (g.dataset.day < today) g.remove(); });
    if (!$('[data-day]', gigs)) gigs.remove();
  }

  /* tooltip คำขยายรส: ชี้ โฟกัส หรือแตะ ปิดด้วย Esc */
  var tip = document.createElement('p'), owner, later; tip.className = 'tip'; tip.hidden = true; tip.setAttribute('aria-hidden', 'true'); document.body.appendChild(tip);
  function hideTip() { clearTimeout(later); tip.hidden = true; owner = null; }
  function showTip(el, ms) {
    clearTimeout(later); owner = el; tip.textContent = el.dataset.tip; tip.hidden = false;
    var r = document.createRange(); r.selectNodeContents($('span', el) || el);
    var a = r.getBoundingClientRect(), t = tip.getBoundingClientRect(), W = document.documentElement.clientWidth, x = a.left + a.width / 2 - t.width / 2, y = a.top - t.height - 14;
    var over = el.dataset.side === 'right' && W >= 960;
    tip.style.pointerEvents = over ? 'none' : ''; // ทับพื้นที่กดของคำรส จึงต้องคลิกทะลุได้
    if (over) { x = a.right + 18; y = a.top + a.height / 2 - t.height / 2; }
    else if (el.dataset.side || y < 8) y = a.bottom + 14;
    tip.style.left = Math.max(12, Math.min(W - t.width - 12, x)) + 'px'; tip.style.top = y + 'px';
    if (ms) later = setTimeout(hideTip, ms);
  }
  var touch = false;
  addEventListener('pointerdown', function (e) { touch = e.pointerType !== 'mouse'; if (owner && !e.target.closest('[data-tip],.tip')) hideTip(); }, true);
  $$('[data-tip]').forEach(function (el) {
    el.addEventListener('pointerenter', function (e) { if (e.pointerType === 'mouse') showTip(el); });
    el.addEventListener('pointerleave', function (e) { if (e.pointerType === 'mouse') { clearTimeout(later); later = setTimeout(hideTip, 160); } });
    el.addEventListener('focusin', function (e) { if (e.target.matches(':focus-visible')) showTip(el); });
    el.addEventListener('focusout', function () { if (owner === el) hideTip(); });
    el.addEventListener('click', function (e) { if (touch && (e.target.matches('input') || el.matches('button'))) showTip(el, 2600); });
  });
  tip.addEventListener('pointerenter', function () { clearTimeout(later); });
  tip.addEventListener('pointerleave', hideTip);
  addEventListener('keydown', function (e) { touch = false; if (e.key === 'Escape') hideTip(); });
  addEventListener('scroll', hideTip, { passive: true }); addEventListener('resize', hideTip);

  /* ถุงที่แตะต่อเนื่องไปหน้ารายละเอียด */
  document.addEventListener('click', function (e) {
    var a = e.target.closest('[data-open]'); if (!a || e.defaultPrevented) return;
    $$('.bag').forEach(function (x) { x.style.viewTransitionName = 'none'; });
    var box = a.closest('.feature,.item,.spread,li'), g = box && $('.bag', box); if (g) g.style.viewTransitionName = 'bag';
  });
  addEventListener('pageshow', function (e) { if (e.persisted) $$('.bag').forEach(function (x) { x.style.viewTransitionName = ''; }); });

  /* ตะกร้า: แยกตามร้าน เพราะหนึ่งออเดอร์มาจากหนึ่งโรงคั่ว */
  function load(shop) {
    var raw = S && shop.slug === S.slug ? memory : [];
    try { raw = JSON.parse(localStorage.getItem('cc-cart-' + shop.slug) || '[]'); } catch (e) {}
    if (!Array.isArray(raw)) return [];
    var used = {};
    return raw.filter(function (l) {
      if (!l || !Object.prototype.hasOwnProperty.call(shop.coffees, l.slug) || (l.size !== '200' && l.size !== '500') || shop.grinds.indexOf(l.grind) < 0) return false;
      var left = shop.coffees[l.slug].max - (used[l.slug] || 0);
      l.qty = Math.min(left, Math.floor(Number(l.qty)) || 0);
      used[l.slug] = (used[l.slug] || 0) + Math.max(0, l.qty);
      return l.qty > 0;
    });
  }
  function badge(n) {
    var count = $('[data-count]'); count.hidden = !n; count.textContent = n;
    $('[data-cart-link]').setAttribute('aria-label', n ? 'ตะกร้า ' + n + ' ถุง' : 'ตะกร้า ว่าง');
  }
  /* สรุปตะกร้าของทุกร้าน ยกเว้นร้านที่เปิดอยู่ */
  function summary(root, except) {
    var total = 0, html = (window.SHOPS || []).map(function (s) {
      if (s.slug === except) return '';
      var c = load(s), n = 0, sub = 0; if (!c.length) return '';
      c.forEach(function (l) { n += l.qty; sub += l.qty * s.coffees[l.slug][l.size]; }); total += n;
      return '<section class="basket"><div><h2>' + s.name + '</h2><p>' + c.map(function (l) { return s.coffees[l.slug].name + ' ' + l.size + ' กรัม × ' + l.qty; }).join('<br>') + '</p></div><p class="price">' + baht(sub) + '<small>' + n + ' ถุง</small></p><a class="btn' + (except ? ' quiet' : '') + '" href="' + root + s.slug + '/cart.html">เปิดตะกร้า<span class="sr"> ' + s.name + '</span></a></section>';
    }).join('');
    return { n: total, html: html };
  }

  /* ค้นหา: ทุกคำต้องเจอ ไม่สนวรรณยุกต์ ตัวอักษรซ้ำ และตัวพิมพ์ใหญ่เล็ก */
  var plain = function (t) { return t.toLowerCase().replace(/\u0e4d\u0e32/g, '\u0e33').replace(/[\u0e47-\u0e4e]/g, '').replace(/([^\s])\1+/g, '$1'); };
  var esc = function (t) { return t.replace(/[&<>"]/g, function (c) { return '&#' + c.charCodeAt(0) + ';'; }); };
  var has = function (text, q) { var h = plain(text); return plain(q).split(/\s+/).every(function (w) { return h.indexOf(w) >= 0; }); };
  var top = $('[data-top]'), search = $('[data-search]'), box = search.elements.q, hits = $('[data-hits]'), toggle = $('[data-search-toggle]');
  var root = search.getAttribute('action').replace('coffees.html', ''), onCatalog = !!$('[data-find]'), told;
  var index = {};
  (window.SHOPS || []).forEach(function (s) { Object.keys(s.coffees).forEach(function (k) { index[s.slug + '/coffee/' + k + '.html'] = { c: s.coffees[k], s: s }; }); });
  function open(on) {
    top.classList.toggle('searching', on); toggle.setAttribute('aria-expanded', on);
    toggle.setAttribute('aria-label', on ? 'ปิดช่องค้นหา' : 'เปิดช่องค้นหา');
    if (!on) hits.hidden = true;
  }
  function suggest() {
    var q = box.value.trim(); clearTimeout(told);
    if (!q || onCatalog) { hits.hidden = true; return; }
    var found = Object.keys(index).filter(function (h) { return has(index[h].c.find, q); });
    found.sort(function (a, b) { return has(index[b].c.name, q) - has(index[a].c.name, q); });
    var rooms = (window.SHOPS || []).filter(function (s) { return has(s.name + ' ' + s.place, q); });
    hits.innerHTML = '<ul>' + rooms.slice(0, 2).map(function (s) { return '<li><a href="' + root + s.slug + '/index.html"><span class="thumb shopmark"><svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M5 10v9h14v-9M3.5 10 5.5 5h13l2 5ZM10 19v-5h4v5"/></svg></span><span><b>' + s.name + '</b><span>โรงคั่ว ' + s.place + '</span></span></a></li>'; }).join('') +
      found.slice(0, 4).map(function (h) { var x = index[h]; return '<li><a href="' + root + h + '"><span class="thumb f-' + x.c.taste + '"><img src="' + root + 'assets/bags/' + x.c.img + '" alt=""></span><span><b>' + x.c.name + '</b><span>' + x.s.name + (x.c.max ? '' : ' (หมด)') + ' · ' + x.c.notes + '</span></span></a></li>'; }).join('') + '</ul>' +
      (found.length ? '<a class="every" href="' + root + 'coffees.html?q=' + encodeURIComponent(q) + '">ดูกาแฟที่ตรงทั้งหมด ' + found.length + ' ตัว</a>' : rooms.length ? '' : '<p>ไม่พบ “' + esc(q) + '”<br>ลองค้นด้วยรส จังหวัด หรือชื่อโรงคั่ว</p>');
    hits.hidden = false;
    told = setTimeout(function () { live.textContent = found.length || rooms.length ? 'พบกาแฟ ' + found.length + ' ตัว' + (rooms.length ? ' โรงคั่ว ' + rooms.length + ' ร้าน' : '') : 'ไม่พบ ' + q; }, 500);
  }
  toggle.addEventListener('click', function () { var on = !top.classList.contains('searching'); open(on); if (on) { box.focus(); suggest(); } });
  box.addEventListener('input', suggest); box.addEventListener('focus', suggest);
  search.addEventListener('submit', function (e) { if (onCatalog || !box.value.trim()) e.preventDefault(); if (onCatalog) box.blur(); });
  search.addEventListener('focusout', function (e) { if (!search.contains(e.relatedTarget)) hits.hidden = true; });
  // Safari ไม่ย้ายโฟกัสไปที่ลิงก์ตอนกด จึงกันไม่ให้รายการปิดก่อนลิงก์ทำงาน
  hits.addEventListener('mousedown', function (e) { e.preventDefault(); });
  search.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
      if (!hits.hidden) { e.preventDefault(); box.focus(); hits.hidden = true; }
      else if (toggle.offsetWidth) { e.preventDefault(); open(false); toggle.focus(); }
    }
    if ((e.key === 'ArrowDown' || e.key === 'ArrowUp') && !hits.hidden) {
      var a = [box].concat($$('a', hits)), i = a.indexOf(document.activeElement); if (i < 0) return;
      e.preventDefault(); a[(i + (e.key === 'ArrowDown' ? 1 : -1) + a.length) % a.length].focus();
      if (document.activeElement === box) hits.hidden = false;
    }
  });
  if (!onCatalog) addEventListener('pageshow', function () { box.value = ''; open(false); });

  /* หน้ารวมกาแฟ: ตัวกรองอยู่ใน URL จึงแชร์ลิงก์และย้อนกลับได้ */
  var find = $('[data-find]');
  if (find) {
    var keys = ['taste', 'band', 'process', 'origin'];
    var run = function (keep) {
      var f = find.elements, n = 0, q = new URLSearchParams(), word = box.value.trim();
      if (word) q.set('q', word);
      keys.forEach(function (k) { if (f[k].value !== 'all') q.set(k, f[k].value); });
      if (f.ready.checked) q.set('ready', '1');
      $$('[data-all] > li').forEach(function (li) {
        var on = keys.every(function (k) { return f[k].value === 'all' || li.dataset[k].split('|').indexOf(f[k].value) >= 0; }) && (!f.ready.checked || li.dataset.ready === 'true') && (!word || has(index[$('.stand', li).getAttribute('href')].c.find, word));
        li.hidden = !on; n += on;
      });
      $('[data-found]').textContent = n + ' ตัว' + (word ? ' ที่ตรงกับ “' + word + '”' : '');
      $('[data-none-title]').textContent = word ? 'ไม่พบกาแฟที่ตรงกับ “' + word + '”' : 'ยังไม่มีกาแฟที่ตรงทุกข้อ';
      $('[data-none-text]').textContent = word ? 'ลองใช้คำสั้นลง ค้นด้วยรส จังหวัด หรือชื่อโรงคั่ว หรือเอาตัวกรองออก' : 'ลองเอาตัวกรองออกสักข้อ เช่น แหล่งปลูกหรือ Process';
      $('.found [data-clear]').hidden = !q.toString() || !n; $('[data-none-all]').hidden = n > 0;
      if (!keep) { live.textContent = 'พบ ' + n + ' ตัว'; try { history.replaceState(null, '', q.toString() ? '?' + q : location.pathname); } catch (e) {} }
    };
    var fromUrl = function () {
      var q = new URLSearchParams(location.search);
      keys.forEach(function (k) { find.elements[k].value = q.get(k) || 'all'; if (!find.elements[k].value) find.elements[k].value = 'all'; });
      find.elements.ready.checked = q.get('ready') === '1';
      box.value = (q.get('q') || '').slice(0, 60); open(!!box.value); run(true);
    };
    find.addEventListener('change', function () { run(); });
    box.addEventListener('input', function () { run(); });
    find.addEventListener('submit', function (e) { e.preventDefault(); });
    $$('[data-clear]').forEach(function (b) { b.addEventListener('click', function () { find.reset(); keys.forEach(function (k) { find.elements[k].value = 'all'; }); find.elements.ready.checked = false; box.value = ''; run(); $('input:checked', find).focus(); }); });
    addEventListener('pageshow', fromUrl); fromUrl();
  }

  /* หน้ารวมโรงคั่ว */
  var pick = $('[data-rooms]');
  if (pick) {
    var sift = function (quiet) {
      var t = pick.elements.taste.value, p = pick.elements.place.value, n = 0, q = new URLSearchParams();
      if (t !== 'all') q.set('taste', t); if (p !== 'all') q.set('place', p);
      $$('[data-room-list] > li').forEach(function (li) { var on = (t === 'all' || li.dataset.taste.split('|').indexOf(t) >= 0) && (p === 'all' || li.dataset.place === p); li.hidden = !on; n += on; });
      $('[data-found]').textContent = n + ' ร้าน'; $('.found [data-clear]').hidden = !q.toString() || !n; $('[data-none-rooms]').hidden = n > 0;
      if (!quiet) { live.textContent = 'พบ ' + n + ' ร้าน'; try { history.replaceState(null, '', q.toString() ? '?' + q : location.pathname); } catch (e) {} }
    };
    var restore = function () { var q = new URLSearchParams(location.search); ['taste', 'place'].forEach(function (k) { pick.elements[k].value = q.get(k) || 'all'; if (!pick.elements[k].value) pick.elements[k].value = 'all'; }); sift(true); };
    pick.addEventListener('change', function () { sift(); });
    pick.addEventListener('submit', function (e) { e.preventDefault(); });
    $$('[data-clear]').forEach(function (b) { b.addEventListener('click', function () { pick.elements.taste.value = 'all'; pick.elements.place.value = 'all'; sift(); $('input:checked', pick).focus(); }); });
    addEventListener('pageshow', restore); restore();
  }

  /* รีวิว: กรองตามคะแนน และฟอร์มทดลองที่เก็บไว้ในเครื่องนี้เท่านั้น ไม่นับในคะแนนของร้าน */
  var voices = $('[data-voices]');
  if (voices) {
    var hear = function () {
      var v = voices.elements.score.value, n = 0;
      $$('[data-voice-list] > li').forEach(function (li) { var on = v === 'all' || (+li.dataset.score > 3) === (v === 'high'); li.hidden = !on; n += on; });
      $('[data-no-voice]').hidden = n > 0; return n;
    };
    voices.addEventListener('change', function () { live.textContent = 'พบ ' + hear() + ' รีวิว'; });
    voices.addEventListener('submit', function (e) { e.preventDefault(); });
    addEventListener('pageshow', hear); hear();
  }
  var draft = $('[data-review]');
  if (draft && S) {
    var SAVED = 'cc-review-' + S.slug, mine = null, slot = $('[data-mine]'), drawer = $('[data-write]');
    try { mine = JSON.parse(localStorage.getItem(SAVED)); } catch (e) {}
    var showMine = function () {
      var ok = mine && typeof mine.text === 'string' && Object.prototype.hasOwnProperty.call(S.coffees, mine.coffee) && /^[1-5]$/.test(mine.all);
      $('summary', drawer).textContent = ok ? 'แก้รีวิวทดลอง' : 'ลองเขียนรีวิว';
      slot.innerHTML = ok ? '<ul class="voice-list"><li><p class="mark"><b>' + mine.all + '</b> จาก 5</p><div><h3>' + S.coffees[mine.coffee].name + '</h3><p>' + esc(mine.text) + '</p><p class="by-line">รีวิวทดลองของคุณ เห็นเฉพาะเครื่องนี้ <button type="button" data-unsay>ลบ</button></p></div></li></ul>' : '';
      if (ok) ['coffee', 'all', 'taste', 'pack', 'time', 'text'].forEach(function (k) { if (mine[k]) draft.elements[k].value = mine[k]; });
    };
    var keep = function (v) { mine = v; try { if (v) localStorage.setItem(SAVED, JSON.stringify(v)); else localStorage.removeItem(SAVED); } catch (e) {} showMine(); };
    draft.elements.text.addEventListener('input', function () { this.setCustomValidity(''); });
    draft.addEventListener('submit', function (e) {
      e.preventDefault();
      var f = draft.elements, text = f.text.value.trim();
      if (!text) { f.text.setCustomValidity('เล่าสั้น ๆ สักหนึ่งประโยค'); f.text.reportValidity(); return; }
      keep({ coffee: f.coffee.value, all: f.all.value, taste: f.taste.value, pack: f.pack.value, time: f.time.value, text: text });
      drawer.open = false; live.textContent = 'บันทึกรีวิวทดลองแล้ว'; $('[data-unsay]').focus({ preventScroll: true }); slot.scrollIntoView({ block: 'center' });
    });
    slot.addEventListener('click', function (e) {
      if (!e.target.closest('[data-unsay]')) return;
      draft.reset(); keep(null); live.textContent = 'ลบรีวิวทดลองแล้ว'; $('summary', drawer).focus();
    });
    showMine();
  }

  if (!S) {
    var all = function () {
      var t = summary('', ''); badge(t.n);
      var box = $('[data-carts]'); if (!box) return;
      box.innerHTML = t.html; $('[data-has-carts]').hidden = !t.n; $('[data-no-carts]').hidden = !!t.n;
    };
    addEventListener('pageshow', all); addEventListener('storage', all); all();
    return;
  }
  var KEY = 'cc-cart-' + S.slug;
  function read() { return load(S); }
  function write(c) { memory = c; try { localStorage.setItem(KEY, JSON.stringify(c)); } catch (e) {} paint(); }
  function room(c, slug) { return S.coffees[slug].max - c.reduce(function (n, l) { return n + (l.slug === slug ? l.qty : 0); }, 0); }
  function add(slug, size, grind) {
    var c = read(), name = S.coffees[slug].name;
    if (room(c, slug) < 1) { live.textContent = name + ' ในตะกร้าครบจำนวนที่สั่งได้แล้ว'; return false; }
    var l = c.filter(function (x) { return x.slug === slug && x.size === size && x.grind === grind; })[0];
    if (l) l.qty++; else c.push({ slug: slug, size: size, grind: grind, qty: 1 });
    write(c);
    live.textContent = 'เพิ่ม ' + name + ' ' + size + ' กรัม ' + grind + ' แล้ว';
    return true;
  }
  function confirmOn(b, ok) {
    clearTimeout(b._t); b._l = b._l || b.textContent;
    b.textContent = ok ? 'เพิ่มแล้ว' : 'ครบจำนวนแล้ว'; b.classList.add('done');
    b._t = setTimeout(function () { b.textContent = b._l; b.classList.remove('done'); }, 1600);
  }
  function paint() {
    var c = read(), n = 0, sub = 0;
    c.forEach(function (l) { n += l.qty; sub += l.qty * S.coffees[l.slug][l.size]; });
    badge(n);
    if (document.body.classList.contains('home')) { bar.hidden = !n; document.body.classList.toggle('has-bar', !!n); $('[data-bar-text]').textContent = n + ' ถุง ' + baht(sub); }
    var lines = $('[data-lines]'); if (!lines) return;
    var o = summary('../', S.slug); $('[data-others]').hidden = !o.n; $('[data-other-list]').innerHTML = o.html;
    $('[data-empty]').hidden = !!n; $('[data-sum]').hidden = !n;
    $('[data-sub]').textContent = baht(sub); $('[data-total]').textContent = baht(sub + S.shipping);
    lines.innerHTML = c.map(function (l, i) {
      var p = S.coffees[l.slug], full = room(c, l.slug) < 1;
      return '<li><a href="coffee/' + l.slug + '.html" tabindex="-1" aria-hidden="true">' + p.bag + '</a><div><h2><a href="coffee/' + l.slug + '.html">' + p.name + '</a></h2><p>' + l.size + ' กรัม ' + l.grind + '</p>' +
        '<div class="qty"><button type="button" data-i="' + i + '" data-d="-1" aria-label="ลด ' + p.name + '"><svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12h14"/></svg></button><span aria-label="จำนวน ' + l.qty + '">' + l.qty + '</span><button type="button" data-i="' + i + '" data-d="1" aria-label="เพิ่ม ' + p.name + '"' + (full ? ' disabled' : '') + '><svg class="icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 5v14M5 12h14"/></svg></button><button class="remove" type="button" data-i="' + i + '" data-d="0" aria-label="ลบ ' + p.name + '">ลบ</button></div></div><p class="price">' + baht(l.qty * p[l.size]) + '</p></li>';
    }).join('');
  }
  document.addEventListener('click', function (e) {
    var b = e.target.closest('button');
    if (b && b.dataset.add) confirmOn(b, add(b.dataset.add, '200', S.grinds[0]));
    if (b && b.dataset.d) {
      var c = read(), i = +b.dataset.i, d = +b.dataset.d, l = c[i]; if (!l) return;
      var name = S.coffees[l.slug].name;
      if (d === 0 || l.qty + d < 1) { c.splice(i, 1); live.textContent = 'ลบ ' + name + ' แล้ว'; } else { l.qty += d; live.textContent = name + ' ' + l.qty + ' ถุง'; }
      write(c);
      var again = $('[data-i="' + i + '"][data-d="' + d + '"]:not(:disabled)') || $('[data-lines] button:not(:disabled)') || $('[data-empty] a'); if (again) again.focus();
    }
  });
  addEventListener('pageshow', paint);
  addEventListener('storage', function (e) { paint(); });

  /* ตัวกรอง */
  var form = $('[data-filters]');
  if (form) {
    var filter = function () {
      var b = form.elements.band.value, r = form.elements.ready.checked, n = 0;
      $$('[data-items] > li').forEach(function (li) { var on = (b === 'all' || li.dataset.band === b) && (!r || li.dataset.ready === 'true'); li.hidden = !on; n += on; });
      $('[data-none]').hidden = n > 0; return n;
    };
    form.addEventListener('change', function () { live.textContent = 'พบ ' + filter() + ' ตัว'; });
    form.addEventListener('submit', function (e) { e.preventDefault(); });
    $('[data-reset]').addEventListener('click', function () { form.reset(); filter(); $('input', form).focus(); });
    filter();
  }

  /* เลือกขนาดและการบด */
  var buy = $('[data-buy]');
  if (buy && buy.elements.size) {
    var price = function () { $('[data-price]').textContent = baht(S.coffees[buy.dataset.buy][buy.elements.size.value]); };
    buy.addEventListener('change', price); price();
    buy.addEventListener('submit', function (e) { e.preventDefault(); confirmOn($('[type=submit]', buy), add(buy.dataset.buy, buy.elements.size.value, buy.elements.grind.value)); });
  }
  paint();
})();
