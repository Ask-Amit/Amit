/* amit_fill.js  v1.04  (2026-12-04, Ryan)
   AmitFill: the one shared feature any Amit form can use. The person presses the icon, Show Amit opens (tagged so its picture comes back HERE), the person captures what they want
   Amit to see, Amit (on the person's OWN Claude, through the Amit Helper) reads it and returns values ONLY for the fields this form listed, and the page fills those fields.
   - The picture is never put into the page's form; only text values go into the listed fields.
   - Filled fields are marked and can be undone. A field that already has typed text is left alone. Anything Amit is not sure of is left empty and listed, with the original picture beside it.
   - Needs: the Amit Helper running, the person signed in to the Hub (the page's Supabase client), their own paid Claude connected (About Me > Security), and the page opened from an Amit site address.
   Use on a form:
     <script src="../amit_fill.js?v=1.01"></script>              (path adjusted per depth)
     amitFillRegister('formKey', [ {key:'street_address', id:'domIdOfTheInput', label:'Street address', hint:'what belongs here'}, ... ]);
     ...heading HTML...${amitFillIcon('formKey')}
   A field with skip:true (or any PIN-encrypted or secret field) must never be listed. Never use a native alert here. */
(function(){
  if (window.amitFillIcon) return;
  var HELPER = 'http://localhost:8710', TAG = 'amit-fill', runs = {};
  var forms = {}, undoBuf = {}, busy = {};

  var css = document.createElement('style');
  css.textContent =
    '.amitfill-btn{display:inline-flex;align-items:center;justify-content:center;width:26px;height:26px;margin-left:10px;vertical-align:middle;border:1px solid var(--gold,#c9a84c);border-radius:6px;background:transparent;color:var(--gold,#c9a84c);cursor:pointer;padding:0}' +
    '.amitfill-btn:hover{background:rgba(201,168,76,.18)}.amitfill-btn svg{width:16px;height:16px}.amitfill-btn[disabled]{opacity:.5;cursor:wait}' +
    '.amitfill-note{margin:8px 0 12px;padding:10px 12px;border:1px solid var(--gold,#c9a84c);border-radius:8px;background:rgba(201,168,76,.08);font-size:12.5px;line-height:1.45;color:inherit;display:flex;gap:12px;align-items:flex-start}' +
    '.amitfill-note img{max-width:150px;max-height:110px;border-radius:6px;border:1px solid rgba(255,255,255,.18);flex:none}' +
    '.amitfill-note b{color:var(--gold,#c9a84c)}.amitfill-note button{margin-left:8px;border:1px solid var(--gold,#c9a84c);background:transparent;color:var(--gold,#c9a84c);border-radius:5px;padding:2px 9px;cursor:pointer;font-size:12px}' +
    '.amitfill-filled{outline:2px solid var(--gold,#c9a84c)!important;outline-offset:1px}' +
    '#amitFillToast{position:fixed;top:14px;left:50%;transform:translateX(-50%);z-index:2147483000;max-width:min(720px,92vw);padding:12px 40px 12px 14px;border:1px solid var(--gold,#c9a84c);border-radius:10px;background:#10202f;color:#f0e8d0;box-shadow:0 8px 30px rgba(0,0,0,.55);font-size:13px;line-height:1.45;display:none;gap:12px;align-items:flex-start}' +
    '#amitFillToast img{max-width:150px;max-height:110px;border-radius:6px;border:1px solid rgba(255,255,255,.18);flex:none}#amitFillToast b{color:var(--gold,#c9a84c)}' +
    '#amitFillToast .aft-x{position:absolute;top:6px;right:10px;cursor:pointer;opacity:.7;font-size:15px}#amitFillToast button.aft-undo{margin-left:8px;border:1px solid var(--gold,#c9a84c);background:transparent;color:var(--gold,#c9a84c);border-radius:5px;padding:2px 9px;cursor:pointer;font-size:12px}';
  document.head.appendChild(css);

  function esc(s){ return String(s == null ? '' : s).replace(/[&<>"']/g, function(c){ return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]; }); }
  function clean(k){ return String(k).replace(/[^\w-]/g, ''); }
  function sleep(ms){ return new Promise(function(r){ setTimeout(r, ms); }); }
  async function helperGet(path){ try { var r = await fetch(HELPER + path, { cache: 'no-store' }); return await r.json(); } catch(e){ return null; } }
  async function helperPost(path, obj){
    try { var r = await fetch(HELPER + path, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify(obj) }); var j = null; try { j = await r.json(); } catch(e){} return { status: r.status, body: j }; }
    catch(e){ return null; }
  }
  function blobB64(b){ return new Promise(function(res, rej){ var r = new FileReader(); r.onload = function(){ res(String(r.result).split(',')[1] || ''); }; r.onerror = rej; r.readAsDataURL(b); }); }
  async function hubToken(){
    try { var c = (typeof db !== 'undefined' && db) || window.db || window.sb || window.supabaseClient; var s = await c.auth.getSession(); return (s && s.data && s.data.session && s.data.session.access_token) || ''; } catch(e){ return ''; }
  }

  // The icon: a form (lines) with a spark, "fill this from what I show you".
  window.amitFillIcon = function(formKey){
    var k = clean(formKey);
    return '<button type="button" class="amitfill-btn" data-amitfill="' + k + '" title="AmitFill: show Amit something and it fills in this form" aria-label="AmitFill" onclick="amitFillStart(\'' + k + '\')">' +
      '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="13" height="16" rx="2"/><path d="M6.5 9h6M6.5 13h6M6.5 17h3"/><path d="M19 3v4M17 5h4M20 11v3M18.5 12.5h3"/></svg></button>';
  };

  window.amitFillRegister = function(formKey, fields){
    forms[clean(formKey)] = (fields || []).filter(function(f){ return f && f.key && f.id && !f.skip; });
  };

  function btnOf(k){ return document.querySelector('.amitfill-btn[data-amitfill="' + k + '"]'); }
  // The same message is also shown in a banner at the top of the page that stays even if the form is closed (v1.03: a closed form used to swallow every message).
  function toast(html, imgSrc){
    var t = document.getElementById('amitFillToast');
    if (!t){ t = document.createElement('div'); t.id = 'amitFillToast'; document.body.appendChild(t); }
    t.innerHTML = (imgSrc ? '<img src="' + imgSrc + '" alt="what you showed Amit">' : '') + '<div>' + html + '</div><span class="aft-x" onclick="document.getElementById(&quot;amitFillToast&quot;).style.display=&quot;none&quot;" title="Close">&#10005;</span>';
    t.style.display = 'flex';
  }
  function note(k, html, imgSrc){
    toast(html, imgSrc);
    var b = btnOf(k); if (!b) return null;
    var host = b.parentElement, n = host.parentElement.querySelector('.amitfill-note[data-for="' + k + '"]');
    if (!n){ n = document.createElement('div'); n.className = 'amitfill-note'; n.setAttribute('data-for', k); host.insertAdjacentElement('afterend', n); }
    n.innerHTML = (imgSrc ? '<img src="' + imgSrc + '" alt="what you showed Amit">' : '') + '<div>' + html + '</div>';
    return n;
  }
  function fail(k, plain){ busy[k] = false; window.amitFillActive = false; var b = btnOf(k); if (b) b.disabled = false; note(k, '<b>AmitFill</b>: ' + esc(plain)); }

  window.amitFillUndo = function(k){
    var u = undoBuf[k] || []; u.forEach(function(x){ var el = document.getElementById(x.id); if (el){ el.value = x.prev; el.classList.remove('amitfill-filled'); el.removeAttribute('title'); el.dispatchEvent(new Event('input', { bubbles: true })); el.dispatchEvent(new Event('change', { bubbles: true })); } });
    undoBuf[k] = []; note(k, '<b>AmitFill</b>: undone. The fields are back the way they were.');
  };

  window.amitFillStart = async function(k){
    k = clean(k);
    var fields = forms[k];
    if (!fields || !fields.length) { fail(k, 'This form has not told AmitFill which fields it has yet.'); return; }
    // a new press always starts a fresh run and abandons an older one still waiting (v1.02: pressing again used to be ignored while a first wait was still running)
    runs[k] = (runs[k] || 0) + 1; var myRun = runs[k]; busy[k] = true; window.amitFillActive = true; var btn = btnOf(k);

    // 1. Show Amit opens, tagged so its picture comes back to this page only.
    var from = Date.now() - 2000;
    note(k, '<b>AmitFill</b>: Show Amit is opening. Have what you want Amit to read visible on your screen first (for example Google Maps in another window), then press Capture in Show Amit and drag over it. It comes back here by itself.');
    var j = await helperGet('/api/menu/open?id=show-amit&origin=' + TAG);
    if (!j || !j.ok) { fail(k, 'Show Amit did not open. ' + (j && j.error ? j.error : 'The Amit Helper did not answer; is it running?')); return; }

    // 2. Wait (up to 10 minutes) for the picture made after this press and tagged for AmitFill.
    var blob = null, until = Date.now() + 10 * 60000;
    while (Date.now() < until && !blob && runs[k] === myRun) {
      await sleep(1000);
      var s = await helperGet('/api/showamit/pending');
      if (s && s.id && s.origin === TAG && Number(s.id) >= from) {
        try { var r = await fetch(HELPER + '/api/showamit/pending.png?id=' + encodeURIComponent(s.id), { cache: 'no-store' }); if (r.ok) blob = await r.blob(); } catch(e){}
      }
    }
    if (runs[k] !== myRun) return;
    if (!blob) { fail(k, 'No picture came back from Show Amit. Press the icon to try again.'); return; }
    var thumb = URL.createObjectURL(blob);

    // 3. Send the field list and the picture to the Helper, which reads it on the person's OWN Claude.
    note(k, '<b>AmitFill</b>: <b>Got your picture.</b> Amit is reading it now. This takes a few seconds; you can stay on the page.', thumb);
    var token = await hubToken();
    if (!token) { fail(k, 'You need to be signed in to the Hub for Amit to read this.'); return; }
    var pic = await blobB64(blob);
    var start = await helperPost('/api/script/own-fill', { token: token, fields: fields.map(function(f){ return { key: f.key, label: f.label || f.key, hint: f.hint || '' }; }), picture: pic });
    if (!start) { fail(k, 'The Amit Helper did not answer. Is it running?'); return; }
    if (start.status === 403) { fail(k, 'AmitFill works from the Amit site, not from a page opened from a file on the computer.'); return; }
    var sb = start.body || {};
    if (sb.allowed === false) { fail(k, sb.plain || 'Your own Claude account is not ready for this.'); return; }
    if (!sb.job) { fail(k, sb.plain || 'Amit could not start reading the picture.'); return; }

    // 4. Wait for the answer.
    var res = null, give = Date.now() + 5 * 60000;
    while (Date.now() < give && runs[k] === myRun) {
      await sleep(2000);
      var st = await helperPost('/api/script/own-fill-state', { job: sb.job });
      var b = st && st.body;
      if (b && b.status && b.status !== 'working') { res = b; break; }
    }
    if (runs[k] !== myRun) return;
    if (!res || res.status !== 'answered') { fail(k, (res && res.plain) || 'Amit did not finish reading in time. Press the icon to try again.'); return; }
    var out; try { out = JSON.parse(res.answer); } catch(e){ fail(k, 'Amit\'s answer could not be read. Try again.'); return; }

    if (!document.getElementById(fields[0].id)) { fail(k, 'The form was closed before Amit finished reading. Open the form again and press the icon again.'); return; }
    // 5. Fill ONLY the listed fields, never over typed text; mark them; remember the old values for Undo.
    undoBuf[k] = []; var filled = [], kept = [], unsure = [];
    var vals = out.values || {}, byKey = {};
    fields.forEach(function(f){ byKey[f.key] = f; });
    fields.forEach(function(f){
      var v = vals[f.key]; if (v == null || String(v).trim() === '') return;
      var el = document.getElementById(f.id); if (!el || el.disabled || el.readOnly) return;
      if (String(el.value || '').trim() !== '') { kept.push(f.label || f.key); return; }
      undoBuf[k].push({ id: f.id, prev: el.value });
      el.value = String(v); el.classList.add('amitfill-filled'); el.setAttribute('title', 'Filled by AmitFill: please check it');
      el.dispatchEvent(new Event('input', { bubbles: true })); el.dispatchEvent(new Event('change', { bubbles: true }));
      filled.push(f.label || f.key);
    });
    (out.unsure || []).forEach(function(u){ var f = byKey[u.key]; if (f) unsure.push((f.label || f.key) + (u.why ? ' (' + u.why + ')' : '')); });
    fields.forEach(function(f){ if (vals[f.key] == null && !(out.unsure || []).some(function(u){ return u.key === f.key; })) unsure.push((f.label || f.key) + ' (not shown)'); });

    var html = '<b>AmitFill</b>: ';
    html += out.saw ? 'I see ' + esc(String(out.saw).replace(/^[Ii] see /, '')) + '. ' : '';
    html += filled.length ? 'I filled in <b>' + esc(filled.join(', ')) + '</b>. Please check what is outlined in gold.' : 'I could not find anything clear to fill in.';
    if (kept.length) html += '<br>Left as you typed it: ' + esc(kept.join(', ')) + '.';
    if (unsure.length) html += '<br>I don\'t understand or can\'t see these: ' + esc(unsure.join('; ')) + '. They are left empty. The picture you showed me is on the left.';
    if (filled.length) html += ' <button type="button" onclick="amitFillUndo(\'' + k + '\')">Undo</button>';
    note(k, html, thumb);
    busy[k] = false; window.amitFillActive = false; if (btn) btn.disabled = false;
  };
})();
