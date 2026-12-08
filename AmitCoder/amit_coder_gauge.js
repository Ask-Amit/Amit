/* amit_coder_gauge.js v0.06 (2026-12-07, Ryan): the gauge can sit as a small icon at the bottom of the RIGHT rail of any Amit page (first the Hub). AmitCoderGauge.mount(nav, {small:true, side:'left'}): small = the 50px ring (same as the Workshop's collapsed side bar) with no model/mode lines; side:'left' = the details panel opens to the left of the icon.
   Was v0.03 (2026-12-07): the inner ring is BENCH HEAT, not window fullness. bench = {pct (heat), heatHistory, heatPace, ctx, tokens, share, paceText}. Heat is measured against how fast a bench really spends the 5-hour allowance: 100% at about 300k of history, or when the real 5-hour reading will run out before it resets.
   Was v0.02 (2026-12-06): the dial now sits in a framed box with the model above it and the permission mode below it (moved off the bench). set() also takes model and mode.
   Was v0.01 (2026-12-06, Ryan's approved preview "Workshop usage gauge, names on the ring").
   The usage gauge in the bottom-left corner of Amit's Workshop: three rings drawn locally in SVG (no outside library, no network).
   Outer ring = the weekly limit, middle ring = the 5-hour limit, inner ring = how full the open bench's memory is. Each ring starts at the top and fills clockwise,
   changes colour smoothly from green to red, pulses slowly from 75% and blinks fast from 85%, and carries its own name and percent written along the ring.
   Clicking it opens a panel with the exact figures, the reset times, whether use is ahead of an even pace, and one line saying what to do.
   AmitCoderGauge.mount(navElement)  puts the gauge at the bottom of the side bar (safe to call after every rebuild of the bar).
   AmitCoderGauge.set({h5, wk, bench, readAt})  feeds it. h5 and wk: {pct, resetsAt (ms)} or {pct:null, past:true} after a reset, or null (no reading yet).
       bench: {pct, tokens, share} or null (this bench has no conversation).  readAt: when the readings were taken (ms) or 0.
   AmitCoderGauge.bench(n)  tells it which bench tab is open (1 to 5). Only a bench that holds a conversation shows a figure. */
(function () {
  'use strict';
  if (window.AmitCoderGauge) return;

  var NS = 'http://www.w3.org/2000/svg', C0 = 95;
  var HUE = [[0, 146], [18, 140], [33, 92], [50, 52], [66, 38], [80, 24], [85, 14], [100, 4]];
  var NOCOL = 'hsl(210,12%,42%)';
  function hue(p) { p = Math.max(0, Math.min(100, p)); for (var i = 1; i < HUE.length; i++) if (p <= HUE[i][0]) { var a = HUE[i - 1], b = HUE[i]; return a[1] + (b[1] - a[1]) * (p - a[0]) / (b[0] - a[0]); } return HUE[HUE.length - 1][1]; }
  function col(p) { return p === null ? NOCOL : 'hsl(' + hue(p).toFixed(1) + ',88%,57%)'; }
  function heatWord(p) { return p === null ? 'no reading' : p < 33 ? 'cool' : p < 66 ? 'warming up' : p < 85 ? 'hot' : 'burning'; }
  function word(p) { return p === null ? 'no reading' : p < 33 ? 'fresh' : p < 66 ? 'halfway' : p < 85 ? 'getting full' : 'nearly out'; }
  var RING = [
    { k: 'wk', r: 87, w: 13, name: 'WEEK', s: 'W' },
    { k: 'h5', r: 69, w: 13, name: '5-HOUR', s: '5' },
    { k: 'ctx', r: 51, w: 13, name: 'BENCH HEAT', s: 'B' }
  ];
  var D = { h5: null, wk: null, bench: null, readAt: 0, model: '', mode: '' }, benchNo = 1, collapsed = false, small = false, side = 'right', host = null, svg = null, pop = null, open = false, nav = null, obs = null, elModel = null, elMode = null;

  var CSS = `
#amit-gauge{margin-top:auto;padding:10px 0 2px;display:flex;justify-content:center;flex:none}
#amit-gauge .gbtn{background:none;border:0;padding:3px;border-radius:10px;cursor:pointer;color:inherit;font:inherit}
#amit-gauge .gbtn:hover{background:rgba(201,168,76,.08)}
#amit-gauge .gbox{border:1.5px solid rgba(201,168,76,.55);border-radius:12px;padding:7px 6px 8px;background:rgba(255,255,255,.03);display:flex;flex-direction:column;align-items:center;gap:4px;max-width:100%;box-sizing:border-box}
#amit-gauge .gline{width:100%;text-align:center;font-size:12px;line-height:1.25;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
#amit-gauge .gline small{display:block;opacity:.6;font-size:9.5px;letter-spacing:.1em;text-transform:uppercase}
#amit-gauge .gline b{font-weight:600}
#amit-gauge.small{margin-left:-10px;margin-right:-10px}
#amit-gauge.narrow .gline{display:none}
#amit-gauge.narrow .gbox{border-color:transparent;padding:0;background:none}
#amit-gauge svg{display:block;overflow:visible}
#amit-gauge .track{fill:none;stroke:rgba(255,255,255,.09)}
#amit-gauge .arc{fill:none}
#amit-gauge .tick{stroke:rgba(0,0,0,.35);stroke-width:1.2}
#amit-gauge .pace{stroke:#fff;stroke-width:2.4;stroke-linecap:round}
#amit-gauge .rtxt{font:700 10.4px Georgia,serif;letter-spacing:.05em}
#amit-gauge .lite{fill:rgba(255,255,255,.88)}
#amit-gauge .dark{fill:#07121e}
#amit-gauge .mid{font:700 34px Georgia,serif;text-anchor:middle}
#amit-gauge .warn{animation:agsoft 2.2s ease-in-out infinite}
#amit-gauge .hot{animation:aghot .75s steps(1,end) infinite}
@keyframes agsoft{50%{opacity:.62}}
@keyframes aghot{50%{opacity:.18}}
#amit-gauge-pop{position:fixed;z-index:9999;width:340px;max-width:calc(100vw - 24px);background:var(--card-head,#0f2338);color:var(--text,#f0e8d0);border:2px solid var(--gold,#c9a84c);border-radius:10px;padding:11px 13px;box-shadow:0 10px 30px rgba(0,0,0,.55);font-size:13px;line-height:1.45;display:none}
#amit-gauge-pop.show{display:block}
#amit-gauge-pop h4{margin:0 0 6px;font:600 12px Georgia,serif;letter-spacing:.1em;color:var(--gold2,#e8c56a);text-transform:uppercase}
#amit-gauge-pop .rw{display:flex;gap:8px;align-items:flex-start;margin:6px 0}
#amit-gauge-pop .rw i{width:11px;height:11px;border-radius:3px;margin-top:5px;flex:none}
#amit-gauge-pop .rw small{display:block;opacity:.7;font-size:12px}
#amit-gauge-pop .do{margin-top:9px;padding:8px 10px;border-radius:8px;border:1px solid}
#amit-gauge-pop .age{margin-top:8px;font-size:11.5px;opacity:.65}
`;

  function el(n, a) { var e = document.createElementNS(NS, n); for (var k in a) e.setAttribute(k, a[k]); return e; }
  var rad = function (d) { return d * Math.PI / 180; };
  function pt(deg, r) { return [C0 + r * Math.sin(rad(deg)), C0 - r * Math.cos(rad(deg))]; }
  function arcPath(r, p) { if (p <= 0) return ''; var t = 360 * Math.min(99.95, p) / 100, a = pt(0, r), b = pt(t, r); return 'M ' + a[0].toFixed(2) + ' ' + a[1].toFixed(2) + ' A ' + r + ' ' + r + ' 0 ' + (t > 180 ? 1 : 0) + ' 1 ' + b[0].toFixed(2) + ' ' + b[1].toFixed(2); }

  function value(k) {
    if (k === 'ctx') return (D.bench && D.bench.pct !== null && D.bench.pct !== undefined && benchNo === 1) ? Math.max(0, Math.min(100, D.bench.pct)) : null;
    var w = D[k]; return (w && w.pct !== null && w.pct !== undefined) ? Math.max(0, Math.min(100, w.pct)) : null;
  }
  // how far through its window we are, from the reset time (5 hours, 7 days); null when unknown
  function elapsed(k) { var w = D[k]; if (!w || !w.resetsAt) return null; var len = k === 'h5' ? 5 * 3600e3 : 7 * 86400e3, left = w.resetsAt - Date.now(); if (left <= 0 || left > len) return null; return Math.round((1 - left / len) * 100); }
  function paceNote(k) { var e = elapsed(k), p = value(k); if (e === null || p === null) return ''; return p > e + 5 ? ' · ahead of an even pace' : p < e - 5 ? ' · under an even pace' : ' · about on pace'; }

  function build() {
    if (!host) return;
    host.textContent = '';
    var btn = document.createElement('button'); btn.className = 'gbtn'; btn.type = 'button'; btn.title = 'Usage: click for the details'; btn.setAttribute('aria-label', 'Usage gauge: click for the details');
    host.className = (collapsed ? 'narrow' : '') + (small ? ' small' : '');
    var sz = collapsed ? 50 : 172;   // small (right rail) is the same 50 as the Workshop's collapsed side bar
    svg = el('svg', { viewBox: '0 0 190 190', width: sz, height: sz, role: 'img' });
    var defs = el('defs', {}); svg.appendChild(defs);
    RING.forEach(function (R) {
      var g = el('g', { id: 'ag_' + R.k });
      g.appendChild(el('path', { 'class': 'track', d: arcPath(R.r, 99.95), 'stroke-width': R.w }));
      [33, 66, 85].forEach(function (t) { var a = pt(360 * t / 100, R.r - R.w / 2), b = pt(360 * t / 100, R.r + R.w / 2); g.appendChild(el('line', { x1: a[0], y1: a[1], x2: b[0], y2: b[1], 'class': 'tick' })); });
      g.appendChild(el('path', { 'class': 'arc', id: 'aa_' + R.k, 'stroke-width': R.w, d: '' }));
      var rb = R.r - 3.6, a0 = pt(2, rb), a1 = pt(230, rb);
      defs.appendChild(el('path', { id: 'atp_' + R.k, d: 'M ' + a0[0].toFixed(2) + ' ' + a0[1].toFixed(2) + ' A ' + rb + ' ' + rb + ' 0 1 1 ' + a1[0].toFixed(2) + ' ' + a1[1].toFixed(2) }));
      var mk = el('mask', { id: 'amk_' + R.k, maskUnits: 'userSpaceOnUse', x: 0, y: 0, width: 190, height: 190 });
      mk.appendChild(el('path', { id: 'amkp_' + R.k, fill: 'none', stroke: '#fff', 'stroke-width': R.w + 2, d: '' })); defs.appendChild(mk);
      var tl = el('text', { 'class': 'rtxt lite' }), tpl = el('textPath', { href: '#atp_' + R.k, startOffset: '3', id: 'atl_' + R.k }); tl.appendChild(tpl); g.appendChild(tl);
      var td = el('g', { mask: 'url(#amk_' + R.k + ')' }), tt = el('text', { 'class': 'rtxt dark' }), tpd = el('textPath', { href: '#atp_' + R.k, startOffset: '3', id: 'atd_' + R.k }); tt.appendChild(tpd); td.appendChild(tt); g.appendChild(td);
      if (R.k !== 'ctx') g.appendChild(el('line', { 'class': 'pace', id: 'ap_' + R.k }));
      svg.appendChild(g);
    });
    svg.appendChild(el('text', { x: C0, y: C0 + 13, 'class': 'mid', id: 'amid' }));
    btn.appendChild(svg);
    var box = document.createElement('div'); box.className = 'gbox';
    elModel = document.createElement('div'); elModel.className = 'gline'; elMode = document.createElement('div'); elMode.className = 'gline';
    box.append(elModel, btn, elMode); host.appendChild(box);
    btn.onclick = function (e) { e.stopPropagation(); open = !open; paintPop(); };
    paint();
  }

  function line(e, label, val) { if (!e) return; var s = document.createElement('small'), b = document.createElement('b'); s.textContent = label; b.textContent = val || 'after your first message'; e.textContent = ''; e.title = label + ': ' + b.textContent; e.append(s, b); }
  function paint() {
    if (!svg) return;
    line(elModel, 'Model', D.model); line(elMode, 'Permission mode', D.mode);
    var worst = 0, any = false;
    RING.forEach(function (R) {
      var p = value(R.k), c = col(p), a = svg.querySelector('#aa_' + R.k), d = p === null ? '' : arcPath(R.r, p), label = collapsed ? R.s : R.name + ' ' + (p === null ? '--' : p + '%');
      a.setAttribute('d', d); a.setAttribute('stroke', c);
      svg.querySelector('#amkp_' + R.k).setAttribute('d', d);
      svg.querySelector('#atl_' + R.k).textContent = label; svg.querySelector('#atd_' + R.k).textContent = label;
      var g = svg.querySelector('#ag_' + R.k); g.setAttribute('class', p !== null && p >= 85 ? 'hot' : p !== null && p >= 75 ? 'warn' : '');
      if (p !== null) { any = true; worst = Math.max(worst, p); }
      if (R.k !== 'ctx') {
        var e = elapsed(R.k), pc = svg.querySelector('#ap_' + R.k);
        if (e === null) pc.style.display = 'none';
        else { var ang = 360 * e / 100, a1 = pt(ang, R.r - R.w / 2 - 1), b1 = pt(ang, R.r + R.w / 2 + 1); pc.setAttribute('x1', a1[0]); pc.setAttribute('y1', a1[1]); pc.setAttribute('x2', b1[0]); pc.setAttribute('y2', b1[1]); pc.style.display = ''; }
      }
    });
    var m = svg.querySelector('#amid');
    m.textContent = !any ? '' : worst >= 85 ? '!!' : worst >= 66 ? '!' : '✓';
    m.setAttribute('fill', col(worst >= 85 ? 95 : worst >= 66 ? 72 : worst >= 33 ? 40 : 5));
    m.style.animation = worst >= 85 ? 'aghot .75s steps(1,end) infinite' : 'none';
    paintPop();
  }

  function clock(ms) { var d = new Date(ms), mins = Math.max(0, Math.round((ms - Date.now()) / 60000)), t = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); return mins < 1440 ? 'resets ' + t + ' (in ' + Math.floor(mins / 60) + 'h ' + (mins % 60) + 'm)' : 'resets ' + d.toLocaleDateString([], { weekday: 'short' }) + ' ' + t; }
  function fmt(n) { return n >= 1e6 ? (n / 1e6).toFixed(2) + 'M' : n >= 1000 ? Math.round(n / 1000) + 'k' : String(Math.round(n || 0)); }
  function advice() {
    var c = value('ctx'), h = value('h5'), w = value('wk');
    function at(k) { return D[k] && D[k].resetsAt ? ' It ' + clock(D[k].resetsAt) + '.' : ''; }
    if (c !== null && c >= 85) return [95, 'This bench is burning your allowance fast. Save and wrap up, then start a new session now.'];
    if (h !== null && h >= 85) return [95, 'The 5-hour limit is nearly used.' + at('h5') + ' Light work only until then.'];
    if (w !== null && w >= 85) return [95, 'The weekly limit is nearly used.' + at('wk')];
    if (c !== null && c >= 66) return [72, 'This bench is getting expensive. Finish this piece, then wrap up and start a new session.'];
    if (h !== null && h >= 66) return [72, 'The 5-hour limit is getting full.' + at('h5') + ' Plan the rest of the work around that.'];
    if (w !== null && w >= 66) return [72, 'The weekly limit is getting full.' + at('wk') + ' Spread the rest of the week out.'];
    if ((c !== null && c >= 33) || (h !== null && h >= 33) || (w !== null && w >= 33)) return [45, 'Halfway on at least one. Nothing to do yet.'];
    if (c === null && h === null && w === null) return [null, 'No readings yet. They appear after the first reply from Amit.'];
    return [5, 'All clear. Everything is fresh.'];
  }
  function row(color, title, small) {
    var r = document.createElement('div'); r.className = 'rw';
    var i = document.createElement('i'); i.style.background = color;
    var d = document.createElement('div'), b = document.createElement('b'), s = document.createElement('small'); b.textContent = title; s.textContent = small; d.append(b, s); r.append(i, d); return r;
  }
  function paintPop() {
    if (!pop) return;
    pop.textContent = '';
    if (!open) { pop.classList.remove('show'); return; }
    var h = document.createElement('h4'); h.textContent = 'Usage'; pop.appendChild(h);
    var c = value('ctx'), hv = value('h5'), wv = value('wk');
    var bt = c === null ? (benchNo === 1 ? 'nothing used in this bench yet' : 'this bench has no conversation yet')
      : 'Every message re-reads about ' + fmt(D.bench.ctx) + ' of history before it does anything, and one message makes many requests. ' + fmt(D.bench.tokens) + ' tokens used so far' + (D.bench.share ? ' · about ' + Math.round(D.bench.share) + '% of the 5-hour limit' : '') + '. History heat ' + D.bench.heatHistory + '%' + (D.bench.heatPace ? ', pace heat ' + D.bench.heatPace + '%' : '') + (D.bench.heatCost ? ', cost-per-message heat ' + D.bench.heatCost + '%' : '') + '.' + (D.bench.paceText ? ' ' + D.bench.paceText : '');
    pop.appendChild(row(col(c), 'Bench ' + benchNo + ' (this one): ' + heatWord(c), bt));
    function win(k, label, v) {
      var w = D[k], t = v === null ? (w && w.past ? 'has reset, waiting for a new reading' : 'no reading yet') : v + '% used' + (w && w.resetsAt ? ' · ' + clock(w.resetsAt) : '') + paceNote(k);
      pop.appendChild(row(col(v), label + ': ' + word(v), t));
    }
    win('h5', '5-hour limit', hv); win('wk', 'Week', wv);
    var a = advice(), dv = document.createElement('div'); dv.className = 'do'; dv.textContent = a[1]; dv.style.borderColor = a[0] === null ? 'rgba(255,255,255,.3)' : col(a[0]); dv.style.color = a[0] === null ? 'inherit' : col(a[0]); pop.appendChild(dv);
    if (D.readAt) { var mins = Math.floor((Date.now() - D.readAt) / 60000), ag = document.createElement('div'); ag.className = 'age'; ag.textContent = 'These readings were taken ' + (mins < 1 ? 'just now' : mins < 90 ? mins + ' min ago' : mins < 2880 ? Math.round(mins / 60) + ' hours ago' : Math.round(mins / 1440) + ' days ago') + ' and update when Amit next replies.'; pop.appendChild(ag); }
    var r = host.getBoundingClientRect();
    if (side === 'left') { pop.style.left = 'auto'; pop.style.right = Math.max(8, window.innerWidth - r.left + 10) + 'px'; }
    else { pop.style.right = 'auto'; pop.style.left = Math.min(window.innerWidth - 352, r.right + 10) + 'px'; }
    pop.style.bottom = Math.max(8, window.innerHeight - r.bottom) + 'px';
    pop.classList.add('show');
  }

  function ensure() {
    if (!document.getElementById('amit-gauge-css')) { var st = document.createElement('style'); st.id = 'amit-gauge-css'; st.textContent = CSS; document.head.appendChild(st); }
    if (!pop) { pop = document.createElement('div'); pop.id = 'amit-gauge-pop'; document.body.appendChild(pop); document.addEventListener('click', function (e) { if (open && !pop.contains(e.target)) { open = false; paintPop(); } }); document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && open) { open = false; paintPop(); } }); }
    if (!host) { host = document.createElement('div'); host.id = 'amit-gauge'; }
  }

  window.AmitCoderGauge = {
    version: '0.06',
    mount: function (navEl, opts) {
      if (!navEl) return; ensure(); nav = navEl; opts = opts || {}; small = !!opts.small; side = opts.side === 'left' ? 'left' : 'right';
      var was = collapsed; collapsed = small || nav.classList.contains('collapsed');
      if (host.parentNode !== nav) nav.appendChild(host);
      if (!svg || was !== collapsed) build();
      if (!obs && window.MutationObserver) { obs = new MutationObserver(function () { var c = small || nav.classList.contains('collapsed'); if (c !== collapsed) { collapsed = c; build(); } }); obs.observe(nav, { attributes: true, attributeFilter: ['class'] }); }
    },
    set: function (d) { d = d || {}; D = { h5: d.h5 || null, wk: d.wk || null, bench: d.bench || null, readAt: d.readAt || 0, model: d.model || '', mode: d.mode || '' }; paint(); },
    bench: function (n) { benchNo = n || 1; paint(); }
  };
  setInterval(function () { if (svg) paint(); }, 30000);   // pace ticks and "taken N min ago" move on their own
})();
