/* fake_helper.js v2 (2026-12-25): a pretend Amit Helper link for test_workshop.ps1. It replaces amit_coder_link.js in a temporary copy of the page, so the
   Workshop screen believes it is connected to a computer. Pressing send plays a short pretend job (a tool step, a result and a reply).
   window.__t counts what the main bench asked of it; window.__tb[name] does the same for every other bench (forBench(name)), each with its own events
   (window.__fireB(name, kind, data) plays one), so a check can prove that benches are independent. A microphone "cut" is never answered, to prove that Enter still sends. */
window.__t = { sent: 0, cut: 0, answer: null };
window.__tb = {};
(function () {
  var mseq = 1, links = {}, fires = {};
  function make(bench) {
    var onEv = null, n = 0, T = bench ? (window.__tb[bench] = { sent: 0, answer: null, quit: 0, bg: false, perms: 0 }) : window.__t;
    function ev(d) { if (onEv) onEv({ n: ++n, t: Date.now(), kind: 'claude', data: d }); }
    function job() {
      var tag = (bench || 'main') + T.sent;
      ev({ type: 'system', subtype: 'init', model: 'claude-sonnet-5', permissionMode: 'default', session_id: 's' + tag });
      ev({ type: 'stream_event', event: { type: 'message_start', message: { usage: { input_tokens: 10 } } } });
      ev({ type: 'stream_event', event: { type: 'content_block_start', index: 0, content_block: { type: 'tool_use', id: 't' + tag, name: 'Read' } } });
      ev({ type: 'assistant', message: { content: [{ type: 'tool_use', id: 't' + tag, name: 'Read', input: { file_path: 'Outstanding.html' } }] } });
      var id = 't' + tag;
      setTimeout(function () {
        ev({ type: 'user', message: { content: [{ type: 'tool_result', tool_use_id: id, content: 'the page text' }] } });
        ev({ type: 'result', result: 'TEST REPLY from ' + (bench || 'main') + ': I read the page and changed nothing.', num_turns: 2, duration_ms: 7500, usage: { input_tokens: 10, output_tokens: 5 }, modelUsage: {} });
      }, bench ? 6000 : 800);   /* another bench's job takes six seconds, so a check can switch away while it is still running */
    }
    fires[bench] = function (kind, data) { if (onEv) onEv({ n: ++n, t: Date.now(), kind: kind, data: data }); };
    var over = {
      state: function () { return { code: 'local-ready', computer: 'TEST-COMPUTER' }; },
      onState: function (f) { f({ code: 'local-ready', computer: 'TEST-COMPUTER' }); return function () { T.unsub = (T.unsub || 0) + 1; }; },   // returns the unsubscribe the real link now gives (link v0.14)
      onEvent: function (f) { onEv = f; },
      lastError: function () { return ''; },
      projects: function () { return Promise.resolve(['AmitBooks']); },
      answer: function (id, answers) { T.answer = { id: id, answers: answers }; return Promise.resolve(true); },
      permission: function () { return Promise.resolve(true); },
      permissions: function () { if (bench) T.perms++; return Promise.resolve(true); },
      send: function () { T.sent++; setTimeout(job, 200); return Promise.resolve(true); },
      micWords: function (a) { if (a === -1) return Promise.resolve({ seq: 1 }); if (window.__micFail > 0) { window.__micFail--; return Promise.resolve(null); } return new Promise(function (res) { window.__micPoke = function (events, gap) { window.__micPoke = null; var o = { seq: ++mseq, events: events }; if (gap) o.gap = true; res(o); }; }); },
      mic: function (a) { if (a === 'cut') { window.__t.cut++; if (window.__cutAnswers) { return new Promise(function (r) { setTimeout(function () { if (window.__cutFinal && window.__micPoke) window.__micPoke([{ k: 'final', t: window.__cutFinal }]); r({ ok: true }); }, window.__cutDelay || 50); }); } return new Promise(function () {}); } return Promise.resolve({ ok: true }); }
    };
    return new Proxy(over, { get: function (t, k) { if (k in t) return t[k]; return function () { return Promise.resolve(false); }; } });
  }
  var main = make('');
  // main-bench extras: forBench(name) hands out one pretend link per bench; closeBench ends it; setBackground is recorded
  var extra = {
    forBench: function (name) { if (!name || name === 'main') return window.AmitCoderLink; return links[name] || (links[name] = make(name)); },
    closeBench: function (name) { if (window.__tb[name]) window.__tb[name].quit++; delete links[name]; return Promise.resolve(true); },
    benches: function () { return true; },
    setBackground: function (name, yes) { if (window.__tb[name]) window.__tb[name].bg = !!yes; }
  };
  window.__fire = function (kind, data) { fires[''](kind, data); };     // plays an engine event on the main bench (a question asked in the page)
  window.__fireB = function (bench, kind, data) { if (fires[bench]) fires[bench](kind, data); };
  window.AmitCoderLink = new Proxy(main, { get: function (t, k) { if (k in extra) return extra[k]; return t[k]; } });
})();
