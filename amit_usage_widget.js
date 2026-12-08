/* amit_usage_widget.js v1.01 (2026-12-07, Ryan): when the right menu is EXPANDED (double-click it) the widget shows the Workshop's expanded view: the big ring in its framed box with the Model line above and the Permission mode line below (the Helper saves both with the readings). Small when the menu is narrow.
   Was v1.00 (2026-12-07, Ryan): THE usage ring, one file for every Amit page. Put <script src="../amit_usage_widget.js"></script> (path to match the page's depth) on any page that has the right rail.
   It finds the right rail by itself and sits at the very bottom of it as a small ring (week, 5-hour, bench heat). Click it for the exact figures, the reset times and one line of advice.
   WHERE THE NUMBERS COME FROM: the Amit Helper on this computer (GET http://localhost:8710/api/usage). The Helper saves the person's own 5-hour and weekly readings the moment Claude Code reports them.
   This file does not read any other page's storage and does not run on a timer. It asks the Helper only (1) when the page loads, (2) after a Claude-powered button finishes (AmitUsage.refresh(), or the page fires the event 'amit-claude-used'; calls to the Helper's Claude routes are also noticed),
   and (3) when the person comes back to the tab. The Helper answers with a tiny "same" when nothing changed. No Helper, or no reading yet: the ring stays grey and says so.
   AmitUsage.refresh()  ask now.   AmitUsage.set({bench:{pct,...}})  a page that has its own third reading (the Workshop's bench heat) may feed it.   AmitUsage.version
   Self-contained: its own style, its own ids (aug-), no outside library, no network except the Helper on this computer. */
(function () {
  'use strict';
  if (window.AmitUsage) return;

  var NS = 'http://www.w3.org/2000/svg', C0 = 95, SIZE = 50;
  var HUE = [[0, 146], [18, 140], [33, 92], [50, 52], [66, 38], [80, 24], [85, 14], [100, 4]];
  var NOCOL = 'hsl(210,12%,42%)';
  function hue(p) { p = Math.max(0, Math.min(100, p)); for (var i = 1; i < HUE.length; i++) if (p <= HUE[i][0]) { var a = HUE[i - 1], b = HUE[i]; return a[1] + (b[1] - a[1]) * (p - a[0]) / (b[0] - a[0]); } return HUE[HUE.length - 1][1]; }
  function col(p) { return p === null ? NOCOL : 'hsl(' + hue(p).toFixed(1) + ',88%,57%)'; }
  function heatWord(p) { return p === null ? 'no reading' : p < 33 ? 'cool' : p < 66 ? 'warming up' : p < 85 ? 'hot' : 'burning'; }
  function word(p) { return p === null ? 'no reading' : p < 33 ? 'fresh' : p < 66 ? 'halfway' : p < 85 ? 'getting full' : 'nearly out'; }
  var RING = [{ k: 'wk', r: 87, w: 13, name: 'WEEK', s: 'W' }, { k: 'h5', r: 69, w: 13, name: '5-HOUR', s: '5' }, { k: 'ctx', r: 51, w: 13, name: 'BENCH HEAT', s: 'B' }];
  var elModel = null, elMode = null;
  var D = { h5: null, wk: null, bench: null, readAt: 0, model: '', mode: '' }, big = false, helper = 'unknown', stamp = '', host = null, svg = null, pop = null, open = false, rail = null, side = 'left', busy = false, lastAsk = 0, timer = null;

  var CSS = '#aug{margin-top:auto;padding:10px 0 2px;display:flex;justify-content:center;flex:none;color:var(--amit-text,var(--text,#f0e8d0))}' +
    '#aug .gbox{border:1.5px solid rgba(201,168,76,.55);border-radius:12px;padding:7px 6px 8px;background:rgba(255,255,255,.03);display:flex;flex-direction:column;align-items:center;gap:4px;max-width:100%;box-sizing:border-box}' +
    '#aug .gline{width:100%;text-align:center;font:12px/1.25 Georgia,serif;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}#aug .gline small{display:block;opacity:.6;font-size:9.5px;letter-spacing:.1em;text-transform:uppercase}#aug .gline b{font-weight:600}' +
    '#aug .gbtn{background:none;border:0;padding:3px;border-radius:10px;cursor:pointer;color:inherit;font:inherit;line-height:0}' +
    '#aug .gbtn:hover{background:rgba(201,168,76,.12)}#aug svg{display:block;overflow:visible}' +
    '#aug .track{fill:none;stroke:rgba(255,255,255,.09)}#aug .arc{fill:none}#aug .tick{stroke:rgba(0,0,0,.35);stroke-width:1.2}#aug .pace{stroke:#fff;stroke-width:2.4;stroke-linecap:round}' +
    '#aug .rtxt{font:700 10.4px Georgia,serif;letter-spacing:.05em}#aug .lite{fill:rgba(255,255,255,.88)}#aug .dark{fill:#07121e}#aug .mid{font:700 34px Georgia,serif;text-anchor:middle}' +
    '#aug .warn{animation:augsoft 2.2s ease-in-out infinite}#aug .hot{animation:aughot .75s steps(1,end) infinite}@keyframes augsoft{50%{opacity:.62}}@keyframes aughot{50%{opacity:.18}}' +
    '#aug-pop{position:fixed;z-index:99999;width:340px;max-width:calc(100vw - 24px);background:var(--card-head,#0f2338);color:var(--text,#f0e8d0);border:2px solid var(--gold,#c9a84c);border-radius:10px;padding:11px 13px;box-shadow:0 10px 30px rgba(0,0,0,.55);font:13px/1.45 Georgia,serif;display:none}' +
    '#aug-pop.show{display:block}#aug-pop h4{margin:0 0 6px;font:600 12px Georgia,serif;letter-spacing:.1em;color:var(--gold2,#e8c56a);text-transform:uppercase}' +
    '#aug-pop .rw{display:flex;gap:8px;align-items:flex-start;margin:6px 0}#aug-pop .rw i{width:11px;height:11px;border-radius:3px;margin-top:5px;flex:none}#aug-pop .rw small{display:block;opacity:.7;font-size:12px}' +
    '#aug-pop .do{margin-top:9px;padding:8px 10px;border-radius:8px;border:1px solid}#aug-pop .age{margin-top:8px;font-size:11.5px;opacity:.65}';

  function el(n, a) { var e = document.createElementNS(NS, n); for (var k in a) e.setAttribute(k, a[k]); return e; }
  var rad = function (d) { return d * Math.PI / 180; };
  function pt(deg, r) { return [C0 + r * Math.sin(rad(deg)), C0 - r * Math.cos(rad(deg))]; }
  function arcPath(r, p) { if (p <= 0) return ''; var t = 360 * Math.min(99.95, p) / 100, a = pt(0, r), b = pt(t, r); return 'M ' + a[0].toFixed(2) + ' ' + a[1].toFixed(2) + ' A ' + r + ' ' + r + ' 0 ' + (t > 180 ? 1 : 0) + ' 1 ' + b[0].toFixed(2) + ' ' + b[1].toFixed(2); }
  function value(k) { if (k === 'ctx') return (D.bench && D.bench.pct !== null && D.bench.pct !== undefined) ? Math.max(0, Math.min(100, D.bench.pct)) : null; var w = D[k]; return (w && w.pct !== null && w.pct !== undefined) ? Math.max(0, Math.min(100, w.pct)) : null; }
  function elapsed(k) { var w = D[k]; if (!w || !w.resetsAt) return null; var len = k === 'h5' ? 5 * 3600e3 : 7 * 86400e3, left = w.resetsAt - Date.now(); if (left <= 0 || left > len) return null; return Math.round((1 - left / len) * 100); }
  function paceNote(k) { var e = elapsed(k), p = value(k); if (e === null || p === null) return ''; return p > e + 5 ? ' · ahead of an even pace' : p < e - 5 ? ' · under an even pace' : ' · about on pace'; }

  function build() {
    if (!host) return; host.textContent = '';
    var btn = document.createElement('button'); btn.className = 'gbtn'; btn.type = 'button'; btn.title = 'Claude usage: click for the details'; btn.setAttribute('aria-label', 'Claude usage: click for the details');
    var room = rail ? rail.clientWidth : 64, sz = big ? 172 : Math.max(36, Math.min(SIZE, room - 8));
    svg = el('svg', { viewBox: '0 0 190 190', width: sz, height: sz, role: 'img' });
    var defs = el('defs', {}); svg.appendChild(defs);
    RING.forEach(function (R) {
      var g = el('g', { id: 'aug_g_' + R.k });
      g.appendChild(el('path', { 'class': 'track', d: arcPath(R.r, 99.95), 'stroke-width': R.w }));
      [33, 66, 85].forEach(function (t) { var a = pt(360 * t / 100, R.r - R.w / 2), b = pt(360 * t / 100, R.r + R.w / 2); g.appendChild(el('line', { x1: a[0], y1: a[1], x2: b[0], y2: b[1], 'class': 'tick' })); });
      g.appendChild(el('path', { 'class': 'arc', id: 'aug_a_' + R.k, 'stroke-width': R.w, d: '' }));
      var rb = R.r - 3.6, a0 = pt(2, rb), a1 = pt(230, rb);
      defs.appendChild(el('path', { id: 'aug_tp_' + R.k, d: 'M ' + a0[0].toFixed(2) + ' ' + a0[1].toFixed(2) + ' A ' + rb + ' ' + rb + ' 0 1 1 ' + a1[0].toFixed(2) + ' ' + a1[1].toFixed(2) }));
      var mk = el('mask', { id: 'aug_mk_' + R.k, maskUnits: 'userSpaceOnUse', x: 0, y: 0, width: 190, height: 190 });
      mk.appendChild(el('path', { id: 'aug_mkp_' + R.k, fill: 'none', stroke: '#fff', 'stroke-width': R.w + 2, d: '' })); defs.appendChild(mk);
      var tl = el('text', { 'class': 'rtxt lite' }), tpl = el('textPath', { href: '#aug_tp_' + R.k, startOffset: '3', id: 'aug_tl_' + R.k }); tl.appendChild(tpl); g.appendChild(tl);
      var td = el('g', { mask: 'url(#aug_mk_' + R.k + ')' }), tt = el('text', { 'class': 'rtxt dark' }), tpd = el('textPath', { href: '#aug_tp_' + R.k, startOffset: '3', id: 'aug_td_' + R.k }); tt.appendChild(tpd); td.appendChild(tt); g.appendChild(td);
      if (R.k !== 'ctx') g.appendChild(el('line', { 'class': 'pace', id: 'aug_p_' + R.k }));
      svg.appendChild(g);
    });
    svg.appendChild(el('text', { x: C0, y: C0 + 13, 'class': 'mid', id: 'aug_mid' }));
    btn.appendChild(svg);
    if (big) { var box = document.createElement('div'); box.className = 'gbox'; elModel = document.createElement('div'); elModel.className = 'gline'; elMode = document.createElement('div'); elMode.className = 'gline'; box.append(elModel, btn, elMode); host.appendChild(box); } else { elModel = elMode = null; host.appendChild(btn); }
    btn.onclick = function (e) { e.stopPropagation(); open = !open; if (open) ask(true); paintPop(); };
    paint();
  }

  function line(e, label, val) { if (!e) return; var sm = document.createElement('small'), b = document.createElement('b'); sm.textContent = label; b.textContent = val || 'after your first message'; e.textContent = ''; e.title = label + ': ' + b.textContent; e.append(sm, b); }
  function paint() {
    if (!svg) return; var worst = 0, any = false; line(elModel, 'Model', D.model); line(elMode, 'Permission mode', D.mode);
    RING.forEach(function (R) {
      var p = value(R.k), c = col(p), a = svg.querySelector('#aug_a_' + R.k), d = p === null ? '' : arcPath(R.r, p), label = big ? R.name + ' ' + (p === null ? '--' : p + '%') : R.s;
      a.setAttribute('d', d); a.setAttribute('stroke', c); svg.querySelector('#aug_mkp_' + R.k).setAttribute('d', d);
      svg.querySelector('#aug_tl_' + R.k).textContent = label; svg.querySelector('#aug_td_' + R.k).textContent = label;
      svg.querySelector('#aug_g_' + R.k).setAttribute('class', p !== null && p >= 85 ? 'hot' : p !== null && p >= 75 ? 'warn' : '');
      if (p !== null) { any = true; worst = Math.max(worst, p); }
      if (R.k !== 'ctx') {
        var e = elapsed(R.k), pc = svg.querySelector('#aug_p_' + R.k);
        if (e === null) pc.style.display = 'none'; else { var ang = 360 * e / 100, a1 = pt(ang, R.r - R.w / 2 - 1), b1 = pt(ang, R.r + R.w / 2 + 1); pc.setAttribute('x1', a1[0]); pc.setAttribute('y1', a1[1]); pc.setAttribute('x2', b1[0]); pc.setAttribute('y2', b1[1]); pc.style.display = ''; }
      }
    });
    var m = svg.querySelector('#aug_mid'); m.textContent = !any ? '' : worst >= 85 ? '!!' : worst >= 66 ? '!' : '✓';
    m.setAttribute('fill', col(worst >= 85 ? 95 : worst >= 66 ? 72 : worst >= 33 ? 40 : 5)); m.style.animation = worst >= 85 ? 'aughot .75s steps(1,end) infinite' : 'none';
    paintPop();
  }

  function clock(ms) { var d = new Date(ms), mins = Math.max(0, Math.round((ms - Date.now()) / 60000)), t = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); return mins < 1440 ? 'resets ' + t + ' (in ' + Math.floor(mins / 60) + 'h ' + (mins % 60) + 'm)' : 'resets ' + d.toLocaleDateString([], { weekday: 'short' }) + ' ' + t; }
  function advice() {
    var c = value('ctx'), h = value('h5'), w = value('wk');
    function at(k) { return D[k] && D[k].resetsAt ? ' It ' + clock(D[k].resetsAt) + '.' : ''; }
    if (helper === 'down') return [null, 'The Amit Helper on this computer is not answering, so there are no readings. Start the Helper and they appear.'];
    if (c !== null && c >= 85) return [95, 'This bench is burning your allowance fast. Save and wrap up, then start a new session now.'];
    if (h !== null && h >= 85) return [95, 'The 5-hour limit is nearly used.' + at('h5') + ' Light work only until then.'];
    if (w !== null && w >= 85) return [95, 'The weekly limit is nearly used.' + at('wk')];
    if (c !== null && c >= 66) return [72, 'This bench is getting expensive. Finish this piece, then wrap up and start a new session.'];
    if (h !== null && h >= 66) return [72, 'The 5-hour limit is getting full.' + at('h5') + ' Plan the rest of the work around that.'];
    if (w !== null && w >= 66) return [72, 'The weekly limit is getting full.' + at('wk') + ' Spread the rest of the week out.'];
    if ((c !== null && c >= 33) || (h !== null && h >= 33) || (w !== null && w >= 33)) return [45, 'Halfway on at least one. Nothing to do yet.'];
    if (c === null && h === null && w === null) return [null, 'No readings yet. They appear after the first reply from Amit on your Claude account.'];
    return [5, 'All clear. Everything is fresh.'];
  }
  function row(color, title, small) { var r = document.createElement('div'); r.className = 'rw'; var i = document.createElement('i'); i.style.background = color; var d = document.createElement('div'), b = document.createElement('b'), s = document.createElement('small'); b.textContent = title; s.textContent = small; d.append(b, s); r.append(i, d); return r; }
  function paintPop() {
    if (!pop) return; pop.textContent = '';
    if (!open) { pop.classList.remove('show'); return; }
    var h = document.createElement('h4'); h.textContent = 'Claude usage'; pop.appendChild(h);
    var c = value('ctx'), hv = value('h5'), wv = value('wk');
    function win(k, label, v) { var w = D[k], t = v === null ? (w && w.past ? 'has reset, waiting for a new reading' : 'no reading yet') : v + '% used' + (w && w.resetsAt ? ' · ' + clock(w.resetsAt) : '') + paceNote(k); pop.appendChild(row(col(v), label + ': ' + word(v), t)); }
    win('h5', '5-hour limit', hv); win('wk', 'Week', wv);
    if (c !== null) pop.appendChild(row(col(c), 'This bench: ' + heatWord(c), 'How fast the open bench is spending your allowance.'));
    var a = advice(), dv = document.createElement('div'); dv.className = 'do'; dv.textContent = a[1]; dv.style.borderColor = a[0] === null ? 'rgba(255,255,255,.3)' : col(a[0]); dv.style.color = a[0] === null ? 'inherit' : col(a[0]); pop.appendChild(dv);
    if (D.readAt) { var mins = Math.floor((Date.now() - D.readAt) / 60000), ag = document.createElement('div'); ag.className = 'age'; ag.textContent = 'These readings were taken ' + (mins < 1 ? 'just now' : mins < 90 ? mins + ' min ago' : mins < 2880 ? Math.round(mins / 60) + ' hours ago' : Math.round(mins / 1440) + ' days ago') + ' and update when Amit next answers on your Claude account.'; pop.appendChild(ag); }
    var r = host.getBoundingClientRect();
    if (side === 'left') { pop.style.left = 'auto'; pop.style.right = Math.max(8, window.innerWidth - r.left + 10) + 'px'; } else { pop.style.right = 'auto'; pop.style.left = Math.min(window.innerWidth - 352, r.right + 10) + 'px'; }
    pop.style.bottom = Math.max(8, window.innerHeight - r.bottom) + 'px'; pop.classList.add('show');
  }

  /* ask the Helper (only on load, after a Claude button, on return to the tab, or when the ring is opened) */
  function base() { return (window.__AMIT_CH_BRIDGE || 'http://localhost:8710'); }
  function win(w) { if (!w || typeof w.utilization !== 'number') return null; var reset = w.resetsAt * 1000; return reset < Date.now() ? { pct: null, resetsAt: reset, past: true } : { pct: Math.round(w.utilization * 100), resetsAt: reset }; }
  function ask(force) {
    var now = Date.now(); if (busy || (!force && now - lastAsk < 4000)) return; busy = true; lastAsk = now;
    var ctl = window.AbortController ? new AbortController() : null, to = setTimeout(function () { if (ctl) ctl.abort(); }, 3000);
    fetch(base() + '/api/usage' + (stamp && !force ? '?since=' + encodeURIComponent(stamp) : ''), { cache: 'no-store', signal: ctl ? ctl.signal : undefined })
      .then(function (r) { return r.json(); })
      .then(function (j) { helper = 'up'; if (j && j.stamp) stamp = j.stamp; if (j && !j.same) { var m = j.meter || {}; D.h5 = win(m.five_hour); D.wk = win(m.seven_day); D.readAt = j.at || 0; D.model = j.model || ''; D.mode = j.mode || ''; } paint(); })
      .catch(function () { helper = 'down'; paint(); })
      .then(function () { clearTimeout(to); busy = false; });
  }
  var later = function () { clearTimeout(timer); timer = setTimeout(function () { ask(false); }, 1500); };

  /* a Claude-powered button on the page just finished: the page may say so, or we notice a call to one of the Helper's Claude routes finishing */
  window.addEventListener('amit-claude-used', later);
  document.addEventListener('visibilitychange', function () { if (!document.hidden) later(); });
  if (window.fetch) {
    var f0 = window.fetch;
    window.fetch = function (input) {
      var u = ''; try { u = typeof input === 'string' ? input : (input && input.url) || ''; } catch (e) {}
      var p = f0.apply(this, arguments);
      if (u && u.indexOf(base()) === 0 && /\/api\/(script|coder|ask|claude|fill|premium)/i.test(u)) p.then(later, later);
      return p;
    };
  }

  function ensure() {
    if (!document.getElementById('aug-css')) { var st = document.createElement('style'); st.id = 'aug-css'; st.textContent = CSS; document.head.appendChild(st); }
    if (!pop) { pop = document.createElement('div'); pop.id = 'aug-pop'; document.body.appendChild(pop); document.addEventListener('click', function (e) { if (open && !pop.contains(e.target)) { open = false; paintPop(); } }); document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && open) { open = false; paintPop(); } }); }
    if (!host) { host = document.createElement('div'); host.id = 'aug'; }
  }
  function mount(r) {
    ensure(); rail = r; var cs = getComputedStyle(r), pl = parseFloat(cs.paddingLeft) || 0, pr = parseFloat(cs.paddingRight) || 0;
    big = r.classList.contains('expanded'); host.style.marginLeft = big ? '0' : -pl + 'px'; host.style.marginRight = big ? '0' : -pr + 'px'; host.style.alignSelf = big ? 'center' : '';
    if (window.MutationObserver && !r.__augObs) { r.__augObs = new MutationObserver(function () { var b = r.classList.contains('expanded'); if (b !== big) { big = b; host.style.marginLeft = big ? '0' : -pl + 'px'; host.style.marginRight = big ? '0' : -pr + 'px'; build(); } }); r.__augObs.observe(r, { attributes: true, attributeFilter: ['class'] }); }
    var b = r.getBoundingClientRect(); side = (b.left + b.width / 2) > window.innerWidth / 2 ? 'left' : 'right';
    r.appendChild(host); build(); ask(true);
  }
  function find() { return document.getElementById('rightRail') || document.querySelector('.right-rail'); }
  function start() {
    var r = find(); if (r) { mount(r); return; }
    if (!window.MutationObserver) return;
    var mo = new MutationObserver(function () { var x = find(); if (x) { mo.disconnect(); mount(x); } });
    mo.observe(document.documentElement, { childList: true, subtree: true }); setTimeout(function () { mo.disconnect(); }, 30000);
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();

  window.AmitUsage = {
    version: '1.01',
    refresh: function () { ask(true); },
    set: function (d) { d = d || {}; D.bench = d.bench || null; paint(); }
  };
})();
