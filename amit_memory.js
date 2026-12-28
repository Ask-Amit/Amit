// amit_memory.js — the ONE way any Amit page records what a signed-in person did, and reads it back.
// Use: <script src="../amit_memory.js"></script>, then:
//   amitRemember(db, { app:'AmitBooks', area:'Business', text:'Balanced the checking account', kind:'milestone' })
//   amitWelcome(db)                      -> where they left off (work screens)
//   amitRecall(db, 'Nehemiah')           -> search back over everything recorded
// db is the page's own signed-in Supabase client. Database side: Database/migration_2026-12-27_001_amit_memory.sql
// area: 'Spiritual' | 'Business' | 'Personal' | 'Craft'
// kind: 'milestone' | 'conversation' | 'commitment' | 'open_item' | 'prayer' | 'note' (general work notes fade after 30 days)
// Never pass passwords, account numbers, money amounts or health details. Remembering never breaks the page that calls it.
(function () {
  async function call(db, fn, args) {
    try {
      if (!db) return null;
      var s = await db.auth.getSession();
      if (!s || !s.data || !s.data.session) return null;   // nobody signed in: nothing is recorded
      var r = await db.rpc(fn, args);
      if (r.error) { console.warn('amit_memory:', r.error.message); return null; }
      return r.data;
    } catch (e) { console.warn('amit_memory:', e && e.message); return null; }
  }
  // A visit to somewhere that has to do with the Lord (2026-12-27): one spiritual line per place, only for a signed-in person,
  // only after they have stayed a few seconds. It records that they were there, never what they made of it.
  var visitTimer = null;
  window.amitVisit = function (db, app, place) {
    clearTimeout(visitTimer);
    visitTimer = setTimeout(function () {
      amitRemember(db, { app: app, area: 'Spiritual', text: 'Visited: ' + place, topic: place, ref: 'visit|' + place });
    }, 5000);
  };
  window.amitRemember = function (db, o) {
    return call(db, 'amit_remember', {
      p_app: o.app, p_domain: o.area, p_text: o.text, p_kind: o.kind || 'note',
      p_topic: o.topic || null, p_left_off: o.leftOff || null, p_place: o.place || null,
      p_source_ref: o.ref || null, p_open: !!o.open
    });
  };
  // call once when a page opens or someone signs in; returns what happened last time (greet === true means they are coming back)
  window.amitArrive = function (db, app, place) { return call(db, 'amit_arrive', { p_app: app, p_place: place || null }); };
  window.amitWelcome = function (db, spiritual) { return call(db, 'amit_welcome', { p_spiritual: !!spiritual }); };
  window.amitRecall = function (db, search, spiritual) {
    return call(db, 'amit_recall', { p_search: search || null, p_spiritual: spiritual === undefined ? null : spiritual, p_limit: 20 });
  };
  // Devotions and Who Is God record themselves; the page only has to include this file.
  function watchPage() {
    var path = decodeURIComponent(location.pathname), dev = /Devotions\/Devotions\.html$/i.test(path), who = /who_is_god\.html$/i.test(path);
    if (!dev && !who) return;
    var own = null;
    function withDb(fn) {
      var d = null; try { if (typeof db !== 'undefined' && db) d = db; } catch (e) {}
      if (d || own) return fn(d || own);
      function make() { own = window.supabase.createClient('https://hleqtjqojksurvkyqixt.supabase.co', 'sb_publishable_0pptfPselXI0V9JmnhXgbA_dAGurCiF'); fn(own); }
      if (window.supabase && window.supabase.createClient) return make();
      var s = document.createElement('script'); s.src = 'https://cdn.jsdelivr.net/npm/@supabase/supabase-js@2'; s.onload = make; document.head.appendChild(s);
    }
    function note(app, place) { withDb(function (d) { amitVisit(d, app, place); }); }
    if (who) { note('Who Is God', 'Who Is God'); return; }
    function name(n) {
      var el = document.getElementById('page-' + n), t = el && (el.getAttribute('data-tip') || el.textContent.trim());
      return t || 'Devotions';
    }
    function seen(n) { note('Devotions', name(n)); }
    if (typeof window.openPage === 'function') { var open = window.openPage; window.openPage = function (n) { var r = open.apply(this, arguments); seen(n); return r; }; }
    var on = document.querySelector('.page-nav.active'); seen(on ? on.id.replace('page-', '') : 1);
  }
  if (document.readyState === 'complete') watchPage(); else window.addEventListener('load', watchPage);
})();
