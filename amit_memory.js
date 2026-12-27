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
})();
