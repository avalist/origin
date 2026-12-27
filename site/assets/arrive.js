// ถุงที่แตะขยายต่อเนื่องเป็นหน้ารายละเอียด และหดกลับเมื่อย้อนกลับ ต้องโหลดก่อนวาดหน้า
(function () {
  function slug(url) { var m = /coffee\/([\w-]+)\.html/.exec(url || ''); return m && m[1]; }
  // เบราว์เซอร์ยกเลิกการเปลี่ยนภาพได้ หน้าใหม่ยังเปิดตามปกติ จึงไม่ถือเป็นข้อผิดพลาด
  function calm(e) { if (e.viewTransition) ['ready', 'finished', 'updateCallbackDone'].forEach(function (k) { var p = e.viewTransition[k]; if (p) p.catch(function () {}); }); }
  addEventListener('pageswap', calm);
  addEventListener('pagereveal', function (e) {
    calm(e);
    var c = document.body && document.body.classList;
    if (!e.viewTransition || !c || !(c.contains('home') || c.contains('overview') || c.contains('catalog'))) return;
    var from = window.navigation && navigation.activation && navigation.activation.from;
    var s = slug(from && from.url); if (!s) return;
    var all = [].slice.call(document.querySelectorAll('[data-bag="' + s + '"]'));
    var el = all.filter(function (b) { var r = b.getBoundingClientRect(); return r.bottom > 0 && r.top < innerHeight && r.width && getComputedStyle(b).visibility === 'visible'; })[0];
    if (!el) return;
    el.style.viewTransitionName = 'bag';
    var clear = function () { el.style.viewTransitionName = ''; };
    e.viewTransition.finished.then(clear, clear);
  });
})();
