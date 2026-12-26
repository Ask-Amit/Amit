/* amit_coder_link.js v0.15 (2026-12-26): micWords has its own 12-second timeout (the Helper holds that request for up to 4 s), so a Helper that stops answering is noticed in 12 s instead of 35 s; get() takes an optional timeout. Was v0.14 (2026-12-26): from the outside code review. (1) A named bench whose event stream stopped (a failed connection) is now reopened after 2 seconds; before, only the main bench’s stream was brought back, so that bench could keep running while its page stopped hearing from it. (2) The attachment check no longer uses one shared “last reply”: each send checks its OWN reply, so two benches sending at once cannot confuse each other. (3) onState() returns a function that removes the listener, so a closed bench stops receiving connection news. Was v0.13 (2026-12-25, Ryan): BENCHES. AmitCoderLink.forBench(name) gives the same set of calls bound to one bench (its own engine, its own event stream); '' or no name is the main bench, which is AmitCoderLink itself. ONE file serves every bench: the connection, sign-in and session key are shared; only the bench name travels with each call (?b=name). setBackground(name, true) makes a bench in the background ask for news quickly instead of holding the request, so a few benches never use up the Helper's request threads. Was v0.12 (2026-12-25): answer(id, answers) added, for questions asked inside the Coder page's own split.
   Was v0.11 (2026-12-02): owner-only gate switched OFF (OWNER_ONLY = false; reasons and how to restore are written beside it).
   v0.10 (2026-11-28): permissions() sends the session's permission set.
   Was v0.08 (2026-11-27: a message can carry attachments) - the ONE connection layer of Amit Coder.
   The coding screen talks only to AmitCoderLink. How the messages travel is a ROUTE behind it:
     local : this computer, through the shared Amit Helper at http://localhost:8710 (routes /api/coder/*)
     away  : another device reaching your computer over the internet (version 2, NOT BUILT)
   A new route is added here; the screen does not change.
   Signed in or not is shown by the page's lock, so this layer shows nothing while signed out.

   WHAT THE SCREEN CALLS (all resolve true/false or data; they never throw):
     AmitCoderLink.refresh()                       look again at which route is available
     AmitCoderLink.state()                         { code, route, computer, missing[], text }
     AmitCoderLink.onState(fn)  .onEvent(fn)       events keep the shape of the proof of concept (kind: claude | local | session | history, data)
     newSession(opts) send(text, opts) permission(id, allow) stop() name(project, piece) open(id, opts) sessions() projects()

   WHAT THE HELPER MUST PROVIDE (not built yet; this is the agreement for it):
     GET  /api/coder/status  -> { coder: true, version }                 says only that the coding routes exist; no private details
     POST /api/coder/connect { token } -> { ok, session, computer, checks: { user, claude, folder }, missing: [plain words] }
          Built in Helper 2.34 (amit_coder_routes.ps1 + amit_coder_engine.js). The Helper itself verifies the Amit sign-in (token), the person's own Claude account (root premium rule) and the Amit folder.
          It must accept only Amit's own site addresses, give each connection its own session key, and refuse preview code and other sites.
     Every later call carries the session key as ?s= and must come from the same site that connected.
     POST /api/coder/<new|send|permission|stop|name|open>     GET /api/coder/<events|sessions|projects>
     events?after=N -> { ok, events: [ { n, t, kind, data } ] }, held up to 5 seconds until there is something new. */
(function () {
  'use strict';
  if (window.AmitCoderLink) return;
  var HELPER = 'http://localhost:8710';
  var stateNow = { code: 'signed-out', route: null, computer: '', missing: [], text: '' };
  var benchesOk = false;   // does the Helper on this computer run benches (several engines at once)? An older one ignores the bench name, so the page must not pretend.
  var stateFns = [], eventFns = [], lastError = '', waitUntil = 0, held = null, session = null, route = null, streamStop = null, looking = null;

  async function call(url, opts, ms) {
    var c = new AbortController(), t = setTimeout(function () { c.abort(); }, ms || 6000);
    try { var r = await fetch(url, Object.assign({ cache: 'no-store', signal: c.signal }, opts || {})); var j = null; try { j = await r.json(); } catch (e) {} return { status: r.status, ok: r.ok, data: j }; }
    catch (e) { return { status: 0, ok: false, data: null }; }
    finally { clearTimeout(t); }
  }
  async function token() {
    try {
      var client = AmitCoderLink.client || (typeof db !== 'undefined' ? db : null);
      var r = await client.auth.getSession(); return (r && r.data && r.data.session && r.data.session.access_token) || null;
    } catch (e) { return null; }
  }
  /* OWNER-ONLY SWITCH (v0.11, 2026-12-02, Ryan's instruction).
     WHY IT EXISTED: added in v0.03 (2026-11-26) while the coding connection was being built. A login that failed the database's cha_is_owner()
       check was treated as signed out: the page looked for no Helper and sent nothing to localhost. Reasons given that day: (1) this page sends
       the sign-in token to whatever answers on localhost:8710 once it claims to have the coding routes, and there is no way yet to confirm it is
       the real Helper; (2) /api/device lets any website read the computer name and id. The gate shrank WHO was exposed to those two items; it
       did not fix them.
     WHY IT WAS TURNED OFF: AmitCoder is meant for anyone signed in to Amit with their own Claude account. Robin (bossconstruct@yahoo.com, her own
       Hub login, her own Claude account) saw no "On this computer" line, no Coding tab and no Permissions tab on the accounting computer, because her
       login is not the owner login. The Helper already checks the sign-in, the person's own Claude account and the Amit folder, so the owner gate was
       not needed for identity. The two localhost items above were STILL OPEN when it was turned off.
     TO TURN IT BACK ON: set OWNER_ONLY to true here AND set CODING_OWNER_ONLY to true in AmitCoder.html (search "CODING_OWNER_ONLY"). NOTE: the amitcoder
       text in Amit_Ask_Live.js (PAGE_CONTEXTS) still says the coding screen is owner only; it was NOT changed on 2026-12-02, so update it when this ships. If a future error shows a stranger's page reaching the wrong local program,
       or a token leaking to a local listener, start there. */
  var OWNER_ONLY = false;
  var ownerMemo = { token: null, yes: false };
  async function isOwner(tok) {
    if (ownerMemo.token === tok) return ownerMemo.yes;
    try {
      var client = AmitCoderLink.client || (typeof db !== 'undefined' ? db : null);
      var r = await client.rpc('cha_is_owner');
      if (r.error) return false;
      ownerMemo = { token: tok, yes: r.data === true }; return ownerMemo.yes;
    } catch (e) { return false; }
  }
  function set(code, extra) {
    var x = Object.assign({ code: code, route: null, computer: '', missing: [] }, extra || {});
    var words = {
      'signed-out': '',
      'checking': 'Checking connection…',
      'local-ready': 'On this computer: ' + x.computer,
      'local-not-ready': 'On this computer: ' + x.computer + ' · coding not ready',
      'none': 'No coding computer connected'
    };
    x.text = words[code] || ''; stateNow = x;
    stateFns.forEach(function (f) { try { f(x); } catch (e) {} });
    paint(x); return x;
  }

  /* ── ROUTE: this computer ── */
  var localRoute = {
    name: 'local',
    look: async function (tok) {
      var dev = await call(HELPER + '/api/device', {}, 3000);
      if (!dev.ok || !dev.data || !dev.data.deviceId) return null;                       // no Helper answered here
      var computer = dev.data.deviceName || 'this computer';
      var st = await call(HELPER + '/api/coder/status', {}, 4000);
      if (!st.ok || !st.data || st.data.coder !== true) return { ready: false, computer: computer, missing: ['This Amit Helper does not have the coding connection yet.'] };
      benchesOk = st.data.benches === true;
      // The sign-in is sent only to a Helper that says it has the coding routes; the Helper does the checking.
      // A failed check is not repeated every few seconds: it asks the account servers and Claude Code each time.
      if (held && Date.now() < waitUntil) return held;
      var c = await call(HELPER + '/api/coder/connect', { method: 'POST', body: JSON.stringify({ token: tok }) }, 20000), d = c.data || {}, k = d.checks || {};
      if (c.ok && d.ok && d.session && k.user === true && k.claude === true && k.folder === true) return { ready: true, computer: d.computer || computer, session: d.session, missing: [] };
      held = { ready: false, computer: computer, missing: d.missing && d.missing.length ? d.missing : ['The Helper could not confirm the coding connection.'] }; waitUntil = Date.now() + 120000;
      return held;
    },
    post: async function (what, body, bench, keep) {   // keep: an object that receives THIS call's reply (keep.data)
      var r = await call(HELPER + '/api/coder/' + what + '?s=' + session + (bench ? '&b=' + bench : ''), { method: 'POST', body: JSON.stringify(body || {}) }, 45000);
      lastError = r.data && r.data.error ? r.data.error : ''; if (keep) keep.data = r.data;
      return !!(r.ok && r.data && r.data.ok !== false);
    },
    get: async function (what, more, bench, ms) { var r = await call(HELPER + '/api/coder/' + what + '?s=' + session + (bench ? '&b=' + bench : '') + (more || ''), {}, ms || 35000); return r.ok && r.data && r.data.ok ? r.data.data : null; },
    // The Helper holds each request open until there is something new (or 5 seconds pass), so replies are passed on as they arrive.
    listen: function (onEvent, onLost, bench, isBackground) {
      var stopped = false, last = 0, mine = session, fails = 0;
      (async function () {
        while (!stopped) {
          var bg = !!(isBackground && isBackground());
          var r = await call(HELPER + '/api/coder/events?s=' + mine + (bench ? '&b=' + bench : '') + '&after=' + last + (bg ? '&wait=0' : ''), {}, 12000);
          if (stopped) return;
          if (r.ok && r.data && r.data.events) { fails = 0; r.data.events.forEach(function (e) { if (e.n > last) { last = e.n; onEvent(e); } }); if (bg) await new Promise(function (res) { setTimeout(res, 2500); }); continue; }
          if (r.status === 401 || r.status === 410 || ++fails > 4) { onLost(); return; }
          await new Promise(function (res) { setTimeout(res, 1500); });
        }
      })();
      return function () { stopped = true; };
    }
  };
  /* ── ROUTE: away (version 2). NOT BUILT: it reports nothing until it is. It will offer the same look / post / get / listen. ── */
  var awayRoute = { name: 'away', look: async function () { return null; } };
  var ROUTES = [localRoute, awayRoute];   // this computer is tried first

  var benchState = {};   // name -> { fns: [], stop: null, bg: false }: one event stream per bench other than the main one
  function benchStreamsStop() { Object.keys(benchState).forEach(function (n) { if (benchState[n].stop) benchState[n].stop(); benchState[n].stop = null; }); }
  function benchStreamOpen(n) {
    var b = benchState[n]; if (!b || b.stop || !route || !session || !b.fns.length) return;
    b.stop = route.listen(function (e) { b.fns.forEach(function (f) { try { f(e); } catch (x) {} }); }, function () { b.stop = null; setTimeout(function () { if (benchState[n] === b) benchStreamOpen(n); }, 2000); }, n, function () { return b.bg; });   // v0.14: a stream that ended is reopened
  }
  function disconnect() { if (streamStop) streamStop(); streamStop = null; benchStreamsStop(); session = null; route = null; }
  async function lookNow() {
    var tok = await token();
    if (!tok) { disconnect(); return set('signed-out'); }
    if (OWNER_ONLY && !(await isOwner(tok))) { disconnect(); return set('signed-out'); }   // see OWNER-ONLY SWITCH above
    if (stateNow.code === 'signed-out') set('checking');
    for (var i = 0; i < ROUTES.length; i++) {
      if (route && route === ROUTES[i] && session) {   // already connected: only make sure it still answers
        var alive = await call(HELPER + '/api/coder/status', {}, 4000);
        if (alive.ok) return stateNow; disconnect();
      }
      var found = await ROUTES[i].look(tok);
      if (!found) continue;
      if (found.ready) {
        disconnect(); route = ROUTES[i]; session = found.session;
        streamStop = route.listen(function (e) { eventFns.forEach(function (f) { try { f(e); } catch (x) {} }); }, function () { disconnect(); set('checking'); setTimeout(refresh, 500); });
        Object.keys(benchState).forEach(benchStreamOpen);
        return set(route.name + '-ready', { route: route.name, computer: found.computer });
      }
      return set(ROUTES[i].name + '-not-ready', { route: ROUTES[i].name, computer: found.computer, missing: found.missing });
    }
    disconnect();
    return set('none', { missing: ['No Amit Helper answered on this device. It may be stopped, not installed, or the browser may be blocking it.'] });
  }
  function refresh() { if (!looking) looking = lookNow().finally(function () { looking = null; }); return looking; }

  /* ── the small label in the header that says which way the page is connected ── */
  function paint(x) {
    var el = document.getElementById('coder-route');
    if (!el) {
      var title = document.getElementById('pageVersion'); if (!title) return;
      el = document.createElement('div'); el.id = 'coder-route';
      el.style.cssText = 'display:none;margin-top:3px;font-size:12px;line-height:1.3;color:var(--amit-text-soft,#f0e8d0);cursor:default;white-space:nowrap';
      title.parentNode.appendChild(el);
    }
    el.style.display = x.text ? '' : 'none';
    var dot = x.code === 'local-ready' ? '#50d78c' : x.code === 'away-ready' ? '#5aa9ff' : x.code === 'checking' ? '#e8be46' : x.code === 'local-not-ready' ? '#e8be46' : '#9a9a9a';
    el.textContent = ''; var d = document.createElement('span'); d.style.cssText = 'display:inline-block;width:9px;height:9px;border-radius:50%;margin-right:6px;background:' + dot;
    el.appendChild(d); el.appendChild(document.createTextNode(x.text)); el.title = x.missing.join(' ');
  }

  async function post(what, body, bench, keep) { return route && session ? route.post(what, body, bench, keep) : false; }
  async function get(what, more, bench, ms) { return route && session ? route.get(what, more, bench, ms) : null; }
  /* The calls of one bench. The main bench ('') is AmitCoderLink itself; forBench(name) gives the same calls for another bench. */
  function calls(bench) {
    return {
      newSession: function (o) { return post('new', o, bench); },
      send: async function (text, o) {                 // true, false, or 'no-attachments' when an older Helper took the words only
        var body = Object.assign({ text: text }, o || {}), keep = {}, ok = await post('send', body, bench, keep);
        if (ok && body.files && !(keep.data && keep.data.data && keep.data.data.files === body.files.length)) return 'no-attachments';
        return ok;
      },
      permission: function (id, allow) { return post('permission', { id: id, allow: !!allow }, bench); },
      answer: function (id, answers) { return post('answer', { id: id, answers: answers }, bench); },   // v0.12: the answer to a question asked inside the page's own split
      stop: function () { return post('stop', undefined, bench); },
      permissions: function (set, confirm) { return post('permissions', set ? { letter: set.letter, name: set.name, choices: set.choices, confirm: !!confirm } : {}, bench); },
      level: function (to, confirm) { return post('level', to ? { level: to, confirm: !!confirm } : {}, bench); },
      understand: function (to) { return post('understand', to ? { level: to } : {}, bench); },
      name: function (project, piece) { return post('name', { project: project, piece: piece }, bench); },
      open: function (id, o) { return post('open', Object.assign({ id: id }, o || {}), bench); },
      sessions: function () { return get('sessions', '', bench); },
      projects: function () { return get('projects', '', bench); },
      // the shared parts, the same for every bench: how the page is connected, and the one microphone and speaker
      refresh: refresh, state: function () { return stateNow; }, lastError: function () { return lastError; }, onState: function (f) { stateFns.push(f); return function () { var k = stateFns.indexOf(f); if (k >= 0) stateFns.splice(k, 1); }; },
      mic: function (action) { return post('mic', { action: action }); },
      micWords: function (after) { return get('mic-words', '&after=' + after, '', 12000); },
      say: function (text) { return post('say', { text: text }); },
      sayStop: function () { return post('say', { stop: true }); },
      sayState: function () { return get('say-state'); },
      leaving: function (mic, voice) {
        if (!route || !session) return;
        var go = function (what, body) { try { fetch(HELPER + '/api/coder/' + what + '?s=' + session, { method: 'POST', body: JSON.stringify(body), keepalive: true }); } catch (e) {} };
        if (mic) go('mic', { action: 'off' }); if (voice) go('say', { stop: true });
      }
    };
  }
  var benchLinks = {};
  window.AmitCoderLink = Object.assign(calls(''), {
    version: '0.15', client: null,
    onEvent: function (f) { eventFns.push(f); },
    benches: function () { return benchesOk; },
    /* a link for one named bench (letters and digits); the same name always gives the same link. Its engine starts the first time it is used. */
    forBench: function (name) {
      if (!name || name === 'main') return window.AmitCoderLink;
      if (!/^[a-z0-9]{1,12}$/.test(name)) return null;
      if (!benchLinks[name]) {
        benchState[name] = benchState[name] || { fns: [], stop: null, bg: false };
        benchLinks[name] = Object.assign(calls(name), { onEvent: function (f) { benchState[name].fns.push(f); benchStreamOpen(name); } });
      }
      return benchLinks[name];
    },
    setBackground: function (name, yes) { if (name && benchState[name]) benchState[name].bg = !!yes; },
    /* closing a bench: its engine is asked to end and its event stream stops (the main bench is never ended this way) */
    closeBench: function (name) {
      if (!name || !benchState[name]) return Promise.resolve(false);
      var b = benchState[name]; if (b.stop) b.stop(); b.stop = null; delete benchState[name]; delete benchLinks[name];
      return post('quit', {}, name);
    }
  });
  function start() {
    refresh();
    try { var cl = AmitCoderLink.client || db; cl.auth.onAuthStateChange(function () { setTimeout(function () { held = null; disconnect(); refresh(); }, 300); }); } catch (e) {}
    setInterval(function () { if (document.visibilityState === 'visible') refresh(); }, 20000);
    document.addEventListener('visibilitychange', function () { if (document.visibilityState === 'visible') refresh(); });
  }
  if (document.readyState === 'complete') setTimeout(start, 0); else window.addEventListener('load', function () { setTimeout(start, 200); });
})();
