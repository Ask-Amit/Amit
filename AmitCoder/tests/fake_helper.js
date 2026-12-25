/* fake_helper.js: a pretend Amit Helper link for test_workshop.ps1. It replaces amit_coder_link.js in a temporary copy of the page, so the
   Workshop screen believes it is connected to a computer. Pressing send plays a short pretend job (a tool step, a result and a reply).
   window.__t counts what the page asked of it. A microphone "cut" is never answered, to prove that Enter still sends. */
window.__t = { sent: 0, cut: 0, answer: null };
(function () {
  var onEv = null, n = 0, mseq = 1;
  function ev(d) { if (onEv) onEv({ n: ++n, t: Date.now(), kind: 'claude', data: d }); }
  function job() {
    ev({ type: 'system', subtype: 'init', model: 'claude-sonnet-5', permissionMode: 'default', session_id: 's' + window.__t.sent });
    ev({ type: 'stream_event', event: { type: 'message_start', message: { usage: { input_tokens: 10 } } } });
    ev({ type: 'stream_event', event: { type: 'content_block_start', index: 0, content_block: { type: 'tool_use', id: 't' + window.__t.sent, name: 'Read' } } });
    ev({ type: 'assistant', message: { content: [{ type: 'tool_use', id: 't' + window.__t.sent, name: 'Read', input: { file_path: 'Outstanding.html' } }] } });
    var id = 't' + window.__t.sent;
    setTimeout(function () {
      ev({ type: 'user', message: { content: [{ type: 'tool_result', tool_use_id: id, content: 'the page text' }] } });
      ev({ type: 'result', result: 'TEST REPLY: I read the page and changed nothing.', num_turns: 2, duration_ms: 7500, usage: { input_tokens: 10, output_tokens: 5 }, modelUsage: {} });
    }, 800);
  }
  window.__fire = function (kind, data) { if (onEv) onEv({ n: ++n, t: Date.now(), kind: kind, data: data }); };   // lets a check play an engine event (a question asked in the page)
  var over = {
    state: function () { return { code: 'local-ready', computer: 'TEST-COMPUTER' }; },
    onState: function (f) { f({ code: 'local-ready', computer: 'TEST-COMPUTER' }); },
    onEvent: function (f) { onEv = f; },
    lastError: function () { return ''; },
    projects: function () { return Promise.resolve(['AmitBooks']); },
    answer: function (id, answers) { window.__t.answer = { id: id, answers: answers }; return Promise.resolve(true); },
    permission: function () { return Promise.resolve(true); },
    send: function () { window.__t.sent++; setTimeout(job, 200); return Promise.resolve(true); },
    micWords: function (a) { if (a === -1) return Promise.resolve({ seq: 1 }); return new Promise(function (res) { window.__micPoke = function (events) { window.__micPoke = null; res({ seq: ++mseq, events: events }); }; }); },
    mic: function (a) { if (a === 'cut') { window.__t.cut++; if (window.__cutAnswers) { return new Promise(function (r) { setTimeout(function () { if (window.__cutFinal && window.__micPoke) window.__micPoke([{ k: 'final', t: window.__cutFinal }]); r({ ok: true }); }, 50); }); } return new Promise(function () {}); } return Promise.resolve({ ok: true }); }
  };
  window.AmitCoderLink = new Proxy(over, { get: function (t, k) { if (k in t) return t[k]; return function () { return Promise.resolve(false); }; } });
})();
