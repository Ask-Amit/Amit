/* workshop_checks.js: the checks that test_workshop.ps1 runs INSIDE the Workshop page (a temporary copy with fake_helper.js standing in for the Helper).
   Each check is ok(name, condition, detail). The results are written into <div id="zz_result"> as JSON, which the runner reads.
   Everything is described in plain words so a failed line says what broke. Keep this file in step with the page: when the Workshop is
   changed on purpose (a new name, a new colour), change the matching line here in the same release. */
(function () {
  var R = [];
  function ok(name, cond, detail) { R.push({ name: name, pass: !!cond, detail: detail === undefined ? '' : String(detail) }); }
  var $ = function (i) { return document.getElementById(i); };
  var wait = function (ms) { return new Promise(function (r) { setTimeout(r, ms); }); };
  var all = function (sel) { return [].slice.call(document.querySelectorAll(sel)); };
  var vis = function (e) { return !!(e && e.offsetParent !== null); };
  var rgb = function (e, prop) { return getComputedStyle(e)[prop].replace(/\s/g, ''); };
  var hueOf = function (s) { var m = /hsl\(([\d.]+)/.exec(s || ''); return m ? parseFloat(m[1]) : -1; };
  function key(el, k, extra) { var ev = new KeyboardEvent('keydown', Object.assign({ key: k, code: k, bubbles: true, cancelable: true }, extra || {})); el.dispatchEvent(ev); return ev; }
  function typeInto(b, text) { b.value = text; b.dispatchEvent(new Event('input', { bubbles: true })); }

  async function run() {
    await wait(1500);

    // ---- the left side bar and the Setup page
    var names = all('#sidebarPages .page-name').map(function (e) { return e.textContent.trim(); });
    ok('Side bar has exactly two tiles: Setup and Workshop', names.join(',') === 'Setup,Workshop', names.join(','));
    var icons = all('#sidebarPages .page-icon').map(function (e) { return e.textContent.codePointAt(0); });
    ok('Setup tile shows a gear and Workshop shows hammer-and-wrench', icons[0] === 0x2699 && icons[1] === 0x1F6E0, icons.map(function (c) { return c.toString(16); }).join(','));
    ok('Setup page heading says Setup', ($('detail-4').querySelector('.detail-heading') || {}).textContent === 'Setup');
    var tabs = all('#ch-tab-nav-4 .ch-tab-btn').map(function (e) { return e.textContent.trim(); });
    ok('Setup has Shortcuts, Permissions and Settings as tabs', ['Shortcuts', 'Permissions', 'Settings'].every(function (t) { return tabs.indexOf(t) >= 0; }), tabs.join(', '));
    ok('Permissions tab says every session uses the starred set', ($('detail-4').textContent || '').indexOf('The set marked') >= 0);
    ok('Settings tab holds the model, effort and setup choices', !!document.querySelector('#cd-prefs-mount #cd-prefs #cd-model'));

    // ---- open the Workshop
    ok('The Coder screen built without an error', !(window.AmitCoderScreen && window.AmitCoderScreen.lastError), String(window.AmitCoderScreen && window.AmitCoderScreen.lastError).slice(0, 300));
    $('page-7').click(); await wait(700);
    // ---- the bench tabs (v7.65): real tabs, named by the focus, "+ Add bench" last, a cross to close
    var tabNames = function () { return all('#ch-tab-nav-7 .bench-tab').map(function (e) { return e.querySelector('.bn').textContent.trim(); }); };
    var activeName = function () { var e = document.querySelector('#ch-tab-nav-7 .bench-tab.active .bn'); return e ? e.textContent.trim() : ''; };
    var addBtn = document.querySelector('#ch-tab-nav-7 .bench-add');
    ok('Workshop shows bench tab(s) and an "Add bench" button as the LAST button', tabNames().length >= 1 && !!addBtn && all('#ch-tab-nav-7 .ch-tab-btn').pop() === addBtn, tabNames().join(','));
    var t0 = tabNames().length;
    var tp = $('cd-topic'); tp.value = 'Christmas'; tp.dispatchEvent(new Event('input', { bubbles: true })); await wait(300);
    ok('The open tab is named by the focus (Christmas)', activeName() === 'Christmas', activeName());
    addBtn.click(); await wait(900);
    ok('Add bench adds one more tab', tabNames().length === t0 + 1, tabNames().join(','));
    ok('The new tab is the open one, blank (New bench), and the Focus box is empty', activeName() === 'New bench' && $('cd-topic').value === '', activeName() + ' / ' + $('cd-topic').value);
    all('#ch-tab-nav-7 .bench-tab')[t0 - 1].click(); await wait(900);
    ok('Choosing the first tab brings its focus back (Christmas)', activeName() === 'Christmas' && $('cd-topic').value === 'Christmas', activeName() + ' / ' + $('cd-topic').value);
    document.querySelector('#ch-tab-nav-7 .bench-tab:nth-last-child(2) .bx').click(); await wait(500);
    ok('The cross closes a tab', tabNames().length === t0, tabNames().join(','));
    ok('Closing a tab that is not open keeps the open one (Christmas)', activeName() === 'Christmas', activeName());

    $('page-4').click(); await wait(300); var hSetup = $('detail-4').querySelector('.detail-head').getBoundingClientRect().height;
    $('page-7').click(); await wait(300); var hShop = $('detail-7').querySelector('.detail-head').getBoundingClientRect().height;
    ok('The Workshop second header is the same height as the Setup header (within 4 px)', Math.abs(hSetup - hShop) <= 4, 'Setup ' + Math.round(hSetup) + ' px, Workshop ' + Math.round(hShop) + ' px');
    ok('Project and Focus sit in the header', !!document.querySelector('#cd-where-mount #cd-where #cd-project') && !!document.querySelector('#cd-where-mount #cd-where #cd-topic'));

    // ---- what is NOT on the bench any more
    ok('No usage rows on the bench (5-hour, week, session line)', !vis($('cd-meter')) && !vis($('cd-sess')));
    ok('No camera button, no Send button, no New/Sessions/Resume buttons on the bench', !vis($('cd-cap')) && !vis($('cd-send')) && !$('cd-new') && !$('cd-newvis') && !vis($('cd-resume')) && !vis($('cd-past-open')));
    ok('No floating "+" Future Ideas button', !$('ideasFab'));
    var top = document.querySelector('#cd .cd-top');
    ok('No thin bar above the conversation', !top || top.offsetHeight === 0, top ? top.offsetHeight : 'gone');
    ok('No "Connected to ..." line on the bench', ($('cd-info').textContent || '') === '' || !vis($('cd-info')), $('cd-info').textContent);
    ok('Plus, microphone, speaker and Stop are there', vis($('cd-add')) && vis($('cd-mic')) && vis($('cd-spk')) && vis($('cd-stop')));

    // ---- colours
    ok('Conversation area is the lighter blue (#0F2338)', rgb($('cd-logmsgs'), 'backgroundColor') === 'rgb(15,35,56)', rgb($('cd-logmsgs'), 'backgroundColor'));
    ok('Message box is the darker blue (#09141F)', rgb($('cd-box'), 'backgroundColor') === 'rgb(9,20,31)', rgb($('cd-box'), 'backgroundColor'));

    // ---- the bench fills the panel (2026-12-27): no dead space, the message box sits at the bottom
    var mountR = $('cd-mount').getBoundingClientRect(), compR = document.querySelector('.cd-bench-host:not([hidden]) .compose').getBoundingClientRect();
    ok('The message box sits at the bottom of the bench (within 6 px)', mountR.height > 300 && Math.abs(mountR.bottom - compR.bottom) <= 6, 'panel bottom ' + Math.round(mountR.bottom) + ', box row bottom ' + Math.round(compR.bottom) + ', panel height ' + Math.round(mountR.height));

    // ---- the message box
    var box = $('cd-box');
    ok('Empty message box is one line tall (38 px), the same as the round buttons', box.offsetHeight === 38 && $('cd-add').offsetHeight === 38, box.offsetHeight + ' / ' + $('cd-add').offsetHeight);
    typeInto(box, 'one\ntwo\nthree\nfour\nfive');
    ok('Box grows for five lines', box.offsetHeight >= 105 && box.offsetHeight <= 140, box.offsetHeight);
    typeInto(box, new Array(30).join('line\n'));
    ok('Box stops growing at about eight lines and scrolls', box.offsetHeight === 200 && box.style.overflowY === 'auto', box.offsetHeight + ' ' + box.style.overflowY);
    typeInto(box, '');
    ok('Box goes back to one line when cleared', box.offsetHeight === 38, box.offsetHeight);

    // ---- Enter sends, and the dialogue
    box.focus(); typeInto(box, 'hello from the test');
    var e1 = key(box, 'Enter');
    ok('Enter sends the message (box cleared, the Helper was asked once)', window.__t.sent === 1 && box.value === '' && e1.defaultPrevented, 'sent=' + window.__t.sent);
    await wait(2500);
    var mine = all('#cd-log .row.mine'), amit = all('#cd-log .row.amit');
    // judged by where the words actually sit on screen, not by the style that is meant to put them there
    var edge = function (row) { var w = row.querySelector('.what').getBoundingClientRect(), l = $('cd-log').getBoundingClientRect(); return { left: Math.round(w.left - l.left), right: Math.round(l.right - w.right), justify: getComputedStyle(row).justifyContent, display: getComputedStyle(row).display }; };
    var em = mine.length ? edge(mine[0]) : null, ea = amit.length ? edge(amit[0]) : null;
    ok('Your message sits against the right side', mine.length === 1 && em.right <= 40 && em.left > 150, mine.length + ' ' + JSON.stringify(em));
    ok('Amit\'s reply sits against the left side', amit.length === 1 && ea.left <= 40, amit.length + ' ' + JSON.stringify(ea));
    ok('Amit\'s reply text arrived', amit.length === 1 && amit[0].textContent.indexOf('TEST REPLY') >= 0);
    var dbtn = amit.length ? amit[0].querySelector('.work-btn.finished') : null;
    ok('Details button is on the same line as the reply, at the far right', !!dbtn && /Details/.test(dbtn.textContent) && amit[0].lastElementChild === dbtn);
    ok('The steps are not in the conversation itself', all('#cd-log details').length === 0);
    if (dbtn) dbtn.click(); await wait(200);
    ok('Clicking Details opens the Details window with the steps', !$('cd-details').hidden && $('cd-details-body').querySelectorAll('details').length >= 3, $('cd-details-body').querySelectorAll('details').length);
    var dr = $('cd-details').getBoundingClientRect(), rr = $('cd').getBoundingClientRect();
    ok('The Details window is full height: it starts near the top of the conversation and reaches down to just above the message box', dr.top - rr.top <= 24 && rr.bottom - dr.bottom <= 130 && dr.height > 0, 'top gap ' + Math.round(dr.top - rr.top) + ' px, bottom gap ' + Math.round(rr.bottom - dr.bottom) + ' px, height ' + Math.round(dr.height) + '');
    $('cd-details-min').click(); await wait(100);
    ok('Minimize puts the Details window away', $('cd-details').hidden);
    ok('Your message bubble is the darker blue', mine.length && rgb(mine[0].querySelector('.you'), 'backgroundColor') === 'rgb(9,20,31)');

    // ---- the usage gauge (the Workshop page no longer mounts it itself: it lives in the right rail of the Hub, so these checks run only if it is here)
    if (!$('amit-gauge')) { ok('Usage gauge is not on this page (it moved to the Hub rail), so its checks are skipped', true); } else {
    var g = window.AmitCoderGauge, gw = $('amit-gauge');
    ok('Usage gauge sits at the bottom of the side bar', !!g && !!gw && gw.parentNode === $('sidebarPages') && $('sidebarPages').lastElementChild === gw);
    var now = Date.now();
    g.set({ h5: { pct: 17, resetsAt: now + 3.9 * 3600e3 }, wk: { pct: 36, resetsAt: now + 3 * 86400e3 }, bench: { pct: 10, tokens: 104000, share: 2 }, readAt: now - 60000, model: 'claude-sonnet-5', mode: 'default' });
    var lab = function (k) { return ($('atl_' + k) || {}).textContent; };
    ok('Each ring carries its own name and percent', lab('wk') === 'WEEK 36%' && lab('h5') === '5-HOUR 17%' && lab('ctx') === 'BENCH 10%', [lab('wk'), lab('h5'), lab('ctx')].join(' | '));
    ok('Rings are green when fresh and yellow-green at 36%', hueOf($('aa_h5').getAttribute('stroke')) > 120 && hueOf($('aa_wk').getAttribute('stroke')) > 70 && hueOf($('aa_wk').getAttribute('stroke')) < 100);
    ok('Nothing pulses at low use, and the middle shows a tick', !$('ag_wk').getAttribute('class') && !$('ag_h5').getAttribute('class') && !$('ag_ctx').getAttribute('class') && $('amid').textContent === '✓');
    ok('Model and permission mode show in the box around the gauge', gw.textContent.indexOf('claude-sonnet-5') >= 0 && gw.textContent.indexOf('default') >= 0);
    gw.querySelector('button').click();
    ok('Clicking the gauge opens the usage panel with three rows and advice', $('amit-gauge-pop').classList.contains('show') && $('amit-gauge-pop').querySelectorAll('.rw').length === 3 && !!$('amit-gauge-pop').querySelector('.do'));
    key(document, 'Escape');
    ok('Escape closes the usage panel', !$('amit-gauge-pop').classList.contains('show'));
    g.set({ h5: { pct: 78, resetsAt: now + 3600e3 }, wk: { pct: 36, resetsAt: now + 3 * 86400e3 }, bench: { pct: 92, tokens: 960000, share: 6 }, readAt: now, model: 'claude-sonnet-5', mode: 'default' });
    ok('78% pulses slowly and 92% blinks fast', $('ag_h5').getAttribute('class') === 'warn' && $('ag_ctx').getAttribute('class') === 'hot');
    ok('92% is red and the middle shows two marks', hueOf($('aa_ctx').getAttribute('stroke')) < 20 && $('amid').textContent === '!!');
    g.set({});
    ok('With no readings the rings show dashes, not zero', lab('wk') === 'WEEK --' && lab('h5') === '5-HOUR --');
    ok('Before the first message the box says so', gw.textContent.indexOf('after your first message') >= 0);

    }

    // ---- Enter with the microphone on, and a Helper that never answers the cut
    $('cd-mic').click(); await wait(700);
    ok('Microphone turned on', $('cd-mic').getAttribute('aria-pressed') === 'true');
    box.focus(); typeInto(box, 'typed with the microphone on');
    var t0 = Date.now(); key(box, 'Enter');
    await wait(300);
    ok('Enter sends AT ONCE (within 0.3 s) with the microphone on when words are typed', window.__t.sent === 2 && box.value === '', 'sent=' + window.__t.sent + ' after ' + (Date.now() - t0) + ' ms');
    $('cd-mic').click(); await wait(500);

    // ---- a phrase still being spoken: Enter collects the last words first, sends ONE message that holds them, and nothing is left behind
    $('cd-mic').click(); await wait(700);
    box.focus(); typeInto(box, '');
    var sentBefore = window.__t.sent;
    window.__cutAnswers = true; window.__cutFinal = ' and the rest';
    window.__micPoke([{ k: 'interim', t: 'hello there' }]); await wait(300);
    ok('Words still being spoken appear in the box', box.value.indexOf('hello there') >= 0, box.value);
    key(box, 'Enter');
    await wait(120);
    ok('Enter sends AT ONCE even while a phrase is still being spoken (within 0.12 s, the words shown in the box go with it)', window.__t.sent === sentBefore + 1 && box.value === '', 'sent=' + window.__t.sent + ' box=' + JSON.stringify(box.value));
    await wait(700);   // the Helper then finishes that phrase in the background and its late words arrive
    ok('The late words of that phrase do not come back into the box', box.value === '', JSON.stringify(box.value));
    ok('It was sent exactly once', window.__t.sent === sentBefore + 1, 'sent=' + window.__t.sent);
    window.__micPoke([{ k: 'interim', t: 'next one' }]); await wait(300);
    ok('The next phrase you speak appears normally afterwards', box.value.indexOf('next one') >= 0, JSON.stringify(box.value));
    window.__cutAnswers = false; box.value = '';
    $('cd-mic').click(); await wait(500);

    // ---- the outside review of the dictation code (v0.59)
    $('cd-mic').click(); await wait(700);
    box.focus(); typeInto(box, 'one'); var s1 = window.__t.sent;
    key(box, 'Enter', { repeat: true }); await wait(250);
    ok('A held Enter (key repeat) does not send with the microphone on', window.__t.sent === s1 && box.value === 'one', 'sent=' + window.__t.sent + ' box=' + JSON.stringify(box.value));
    key(box, 'Enter', { isComposing: true }); await wait(250);
    ok('An Enter that finishes an input-method composition does not send', window.__t.sent === s1, 'sent=' + window.__t.sent);
    key(box, 'Enter'); await wait(300);
    ok('A normal Enter then sends it once', window.__t.sent === s1 + 1, 'sent=' + window.__t.sent);
    window.__micFail = 1; window.__micPoke([{ k: 'interim', t: 'before failure' }]); await wait(400);
    ok('One failed microphone poll does not switch the microphone off', $('cd-mic').getAttribute('aria-pressed') === 'true', String($('cd-voice-text').textContent));
    await wait(1100); window.__micPoke([{ k: 'interim', t: 'after retry' }]); await wait(300);
    ok('After one failed poll the microphone comes back by itself and words arrive again', box.value.indexOf('after retry') >= 0, JSON.stringify(box.value));
    box.value = '';
    window.__micPoke([], true); await wait(300);
    ok('A gap in the microphone events is shown ("some words may have been missed")', /missed/.test($('cd-voice-text').textContent), String($('cd-voice-text').textContent));
    window.__micFail = 99; window.__micPoke([{ k: 'interim', t: 'x' }]); await wait(3200);
    ok('Three failed polls in a row do switch the microphone off, with a message', $('cd-mic').getAttribute('aria-pressed') !== 'true' && /did not answer/.test($('cd-voice-text').textContent), String($('cd-voice-text').textContent));
    window.__micFail = 0; box.value = '';
    $('cd-mic').click(); await wait(700);
    window.__cutAnswers = true; window.__cutFinal = 'spoken words'; window.__cutDelay = 1300;
    var s2 = window.__t.sent; key(box, 'Enter'); await wait(2400);
    ok('When Enter had to wait more than a second for the last words, the status line says how long', window.__t.sent === s2 + 1 && /after Enter/.test($('cd-voice-text').textContent), 'sent=' + (window.__t.sent - s2) + ' text=' + $('cd-voice-text').textContent);
    window.__cutAnswers = false; window.__cutDelay = 0; box.value = '';
    $('cd-mic').click(); await wait(500);

    // ---- words typed in the message box while a question is open answer it (v0.62)
    window.__fire('popup', { request_id: 'qb1', kind: 'question', state: 'ask', items: [{ text: 'Which one?', options: ['A'], notes: [''] }] }); await wait(500);
    box.value = ''; typeInto(box, 'my own words'); window.__t.answer = null; var sB = window.__t.sent;
    key(box, 'Enter'); await wait(500);
    ok('Words typed in the message box answer an open question (Enter)', window.__t.answer && window.__t.answer.id === 'qb1' && window.__t.answer.answers[0] === 'my own words' && window.__t.sent === sB && box.value === '', JSON.stringify(window.__t.answer) + ' sent ' + (window.__t.sent - sB) + ' box ' + JSON.stringify(box.value));
    window.__fire('popup', { request_id: 'qb1', kind: 'question', state: 'answered', text: 'x' }); await wait(300);
    window.__fire('popup', { request_id: 'qb2', kind: 'question', state: 'ask', items: [{ text: 'One?', options: ['A'], notes: [''] }, { text: 'Two?', options: ['B'], notes: [''] }] }); await wait(500);
    box.value = ''; typeInto(box, 'first answer'); window.__t.answer = null; key(box, 'Enter'); await wait(400);
    ok('With two questions the first Enter answers only the first (nothing is sent yet)', !window.__t.answer, JSON.stringify(window.__t.answer));
    box.value = ''; typeInto(box, 'second answer'); key(box, 'Enter'); await wait(500);
    ok('The second Enter answers the second and sends both answers', window.__t.answer && window.__t.answer.id === 'qb2' && window.__t.answer.answers[0] === 'first answer' && window.__t.answer.answers[1] === 'second answer', JSON.stringify(window.__t.answer));
    window.__fire('popup', { request_id: 'qb2', kind: 'question', state: 'answered', text: 'x' }); await wait(300);
    typeInto(box, 'a normal message afterwards'); var sC = window.__t.sent; key(box, 'Enter'); await wait(400);
    ok('With no question open, Enter sends a normal message again', window.__t.sent === sC + 1, 'sent ' + (window.__t.sent - sC));
    box.value = '';

    // ---- a question is asked INSIDE the page's own split (right half), not in a separate window
    await wait(2500);
    box.focus(); typeInto(box, 'a job is running while the question comes'); key(box, 'Enter'); await wait(250);   // a job is in flight, so the page would normally show its Waiting box
    var waitSeen = vis($('cd-status'));
    window.__fire('popup', { request_id: 'q1', kind: 'question', state: 'ask', items: [{ text: 'Which topic?', options: ['Exodus 24', 'A new topic'], notes: ['continue', ''] }] });
    await wait(500);
    var pane = $('cd-action'), qlog = $('cd-log');
    ok('A question opens the right half of the bench (the split), inside the page', !!pane && !pane.hidden && qlog.classList.contains('split'));
    ok('The question and its choices are shown in that pane', pane.textContent.indexOf('Which topic?') >= 0 && pane.querySelectorAll('.qp-opt').length === 2);
    var pw = pane.getBoundingClientRect().width, lw = qlog.getBoundingClientRect().width;
    ok('A job in flight shows its status box (so the next check is meaningful)', waitSeen);
    ok('No second "Waiting for you" box while the question is in the split', !vis($('cd-status')) || $('cd-status').dataset.kind !== 'you', $('cd-status') ? $('cd-status').dataset.kind : 'none');
    ok('The pane takes about half the width of the conversation area', pw > lw * 0.4 && pw < lw * 0.6, Math.round(pw) + ' of ' + Math.round(lw));
    var go = pane.querySelector('.qp-go');
    ok('Send my answer waits until a choice is made', go && go.disabled);
    pane.querySelectorAll('.qp-opt')[0].click();
    ok('Choosing enables Send my answer', !go.disabled);
    go.click(); await wait(300);
    ok('The chosen answer goes back to the engine', window.__t.answer && window.__t.answer.id === 'q1' && window.__t.answer.answers[0] === 'Exodus 24', JSON.stringify(window.__t.answer));
    window.__fire('popup', { request_id: 'q1', kind: 'question', state: 'answered', text: 'Which topic?\n\u2192 Exodus 24' }); await wait(400);
    ok('After the answer the split closes again', pane.hidden && !qlog.classList.contains('split'));
    window.__fire('popup', { request_id: 'q2', kind: 'question', state: 'ask', items: [{ text: 'Name it?', options: ['Yes'], notes: [''] }] }); await wait(400);
    var other = $('cd-action').querySelector('.qp-other'); other.value = 'Led in the Spirit'; other.dispatchEvent(new Event('input', { bubbles: true }));
    $('cd-action').querySelector('.qp-go').click(); await wait(300);
    ok('A typed answer ("Other") also goes back', window.__t.answer.id === 'q2' && window.__t.answer.answers[0] === 'Led in the Spirit', JSON.stringify(window.__t.answer));
    // Enter and right-click send the answer from the panel (v0.31)
    window.__fire('popup', { request_id: 'q3', kind: 'question', state: 'ask', items: [{ text: 'Say it?', options: ['Yes'], notes: [''] }] }); await wait(400);
    var o3 = $('cd-action').querySelector('.qp-other');
    var enterKey = function (el, o) { var e = new KeyboardEvent('keydown', Object.assign({ key: 'Enter', bubbles: true, cancelable: true }, o)); el.dispatchEvent(e); return e; };
    window.__t.answer = null; enterKey(o3, {}); await wait(250);
    ok('Enter with no answer yet sends nothing', !window.__t.answer);
    o3.value = 'First line'; o3.dispatchEvent(new Event('input', { bubbles: true }));
    var shifted = enterKey(o3, { shiftKey: true }); await wait(250);
    ok('Shift+Enter does not send (it is a new line)', !window.__t.answer && !shifted.defaultPrevented);
    enterKey(o3, {}); await wait(350);
    ok('Enter sends the typed answer, the same as Send my answer', window.__t.answer && window.__t.answer.id === 'q3' && window.__t.answer.answers[0] === 'First line', JSON.stringify(window.__t.answer));
    window.__fire('popup', { request_id: 'q3', kind: 'question', state: 'answered', text: 'x' }); await wait(300);
    window.__fire('popup', { request_id: 'q4', kind: 'question', state: 'ask', items: [{ text: 'Again?', options: ['Yes'], notes: [''] }] }); await wait(400);
    var o4 = $('cd-action').querySelector('.qp-other'); o4.value = 'Right click answer'; o4.dispatchEvent(new Event('input', { bubbles: true }));
    window.__t.answer = null; var cm = new MouseEvent('contextmenu', { bubbles: true, cancelable: true }); o4.dispatchEvent(cm); await wait(350);
    ok('A right-click sends the answer too', window.__t.answer && window.__t.answer.id === 'q4' && window.__t.answer.answers[0] === 'Right click answer' && cm.defaultPrevented, JSON.stringify(window.__t.answer));
    // ---- benches run at the same time (v7.67): each is its own instance with its own engine; switching only shows one
    var hostSel = function (sel) { return document.querySelector('.cd-bench-host:not([hidden]) ' + sel); };
    var mainBox = hostSel('#cd-box'); typeInto(mainBox, 'main job'); key(mainBox, 'Enter'); await wait(500);
    var sentMain = window.__t.sent;
    document.querySelector('#ch-tab-nav-7 .bench-add').click(); await wait(900);
    var other = Object.keys(window.__tb).filter(function (k) { return window.__tb[k].quit === 0; }).pop();
    var otherBox = hostSel('#cd-box');
    ok('A second bench is its own screen: its own message box, not the main one', !!other && !!otherBox && otherBox !== mainBox, String(other));
    ok('Its engine was asked for the person\'s permission set by itself', window.__tb[other].perms >= 1, String(window.__tb[other].perms));
    typeInto(otherBox, 'second job'); key(otherBox, 'Enter'); await wait(600);
    ok('The second bench sent to ITS engine only (the main one was not touched)', window.__tb[other].sent === 1 && window.__t.sent === sentMain, window.__tb[other].sent + ' / ' + window.__t.sent + ' vs ' + sentMain);
    all('#ch-tab-nav-7 .bench-tab')[0].click(); await wait(2200);   // away from it while its six-second job is still running
    ok('Switching away does not stop it: its tab shows it is working', !!document.querySelector('#ch-tab-nav-7 .bench-tab:nth-last-child(2) .bd.busy'));
    ok('A bench in the background is told to ask for news quickly', window.__tb[other].bg === true);
    await wait(5000);   // the second bench finishes its job while the main bench is the open one
    ok('The second bench\'s reply did not appear in the main bench', hostSel('#cd-logmsgs').textContent.indexOf('from ' + other) < 0);
    all('#ch-tab-nav-7 .bench-tab')[1].click(); await wait(600);
    ok('Back on the second bench its own reply is waiting (it kept working)', hostSel('#cd-logmsgs').textContent.indexOf('TEST REPLY from ' + other) >= 0);
    ok('The second bench does not hold the main bench\'s conversation', hostSel('#cd-logmsgs').textContent.indexOf('main job') < 0);
    ok('The tab is no longer marked working', !document.querySelector('#ch-tab-nav-7 .bench-tab .bd.busy'));
    document.querySelector('#ch-tab-nav-7 .bench-tab:nth-last-child(2) .bx').click(); await wait(500);
    ok('Closing the second bench ends its engine (and only its)', window.__tb[other].quit === 1);
    ok('After closing the open bench the header holds exactly ONE set of Project and Focus boxes (no double header)', document.querySelectorAll('#cd-where-mount #cd-where').length === 1 && document.querySelectorAll('#cd-where').length === Object.keys(window.__tb).filter(function (k) { return window.__tb[k].quit === 0; }).length + 1, document.querySelectorAll('#cd-where-mount #cd-where').length + ' in the header, ' + document.querySelectorAll('#cd-where').length + ' in all');
    ok('Back to the main bench with its conversation', activeName() === 'Christmas' && hostSel('#cd-logmsgs').textContent.indexOf('main job') >= 0, activeName());

    // ---- code review 1.3 and 1.4: an Action Needed card in each of two benches fills ITS OWN parts, and a closed bench is unsubscribed
    var cardOf = function (code) { return { why: 'w', ask: 'ask', code: code, title: 't', walkTitle: 'wt', steps: [{ label: 'a', little: 'a', some: 'a', further: 'a', lot: ['a'] }] }; };
    all('#ch-tab-nav-7 .bench-tab')[0].click(); await wait(400);
    window.AmitCoderScreen.showAction(cardOf('CODE-MAIN-ONE')); await wait(700);
    document.querySelector('#ch-tab-nav-7 .bench-add').click(); await wait(900);
    window.AmitCoderScreen.showAction(cardOf('CODE-SECOND-TWO')); await wait(700);
    var benchNames = Array.prototype.map.call(document.querySelectorAll('.cd-bench-host'), function (h) { return h.getAttribute('data-bench'); });
    var second = benchNames.filter(function (n) { return n !== ''; }).pop();
    var hostOf = function (n) { return document.querySelector('.cd-bench-host[data-bench="' + n + '"]'); };
    var boxMain = hostOf('') && hostOf('').querySelector('#act-sqlBox'), boxSecond = hostOf(second) && hostOf(second).querySelector('#act-sqlBox');
    ok('Two benches can each show an Action Needed card without touching each other', !!boxMain && !!boxSecond && boxMain.innerHTML.indexOf('CODE-MAIN-ONE') >= 0 && boxMain.innerHTML.indexOf('CODE-SECOND-TWO') < 0 && boxSecond.innerHTML.indexOf('CODE-SECOND-TWO') >= 0, 'main: ' + (boxMain ? boxMain.innerHTML.slice(0, 40) : 'none') + ' | second: ' + (boxSecond ? boxSecond.innerHTML.slice(0, 40) : 'none'));
    window.AmitCoderScreen.hideAction();
    document.querySelector('#ch-tab-nav-7 .bench-tab:nth-last-child(2) .bx').click(); await wait(600);
    ok('A closed bench is unsubscribed from the connection news (no listener left behind)', !!window.__tb[second] && window.__tb[second].unsub >= 1, 'unsub=' + (window.__tb[second] && window.__tb[second].unsub));
    window.AmitCoderScreen.hideAction();

    // ---- a refresh comes back to the page and tab that were open (v7.66), run last so it cannot disturb the checks above
    var tabBtn = document.querySelector('#ch-tab-nav-4 [data-ovtab]:nth-child(3)'); var wantTab = tabBtn ? tabBtn.getAttribute('data-ovtab') : null;
    if (tabBtn) { $('page-4').click(); await wait(200); tabBtn.click(); await wait(200); }
    $('page-7').click(); await wait(300);
    ok('The open page is remembered for a refresh', sessionStorage.getItem('amit_coder_page') === '7', String(sessionStorage.getItem('amit_coder_page')));
    all('.page-nav').forEach(function (e) { e.classList.remove('active'); });   // what a fresh load looks like: nothing open yet
    renderAllPages(); await wait(900);
    var act = document.querySelector('.page-nav.active');
    ok('After a refresh the Workshop is still the open page (not the first page)', !!act && act.id === 'page-7', act ? act.id : 'none');
    $('page-4').click(); await wait(300);
    all('.page-nav').forEach(function (e) { e.classList.remove('active'); });
    renderAllPages(); await wait(900);
    var act4 = document.querySelector('.page-nav.active'), tabNow = document.querySelector('#ch-tab-nav-4 .ch-tab-btn.active');
    ok('After a refresh the Setup tab that was open is still open', !!act4 && act4.id === 'page-4' && !!tabNow && tabNow.getAttribute('data-ovtab') === wantTab, (act4 ? act4.id : 'none') + ' / ' + (tabNow ? tabNow.getAttribute('data-ovtab') : 'none') + ' want ' + wantTab);
  }

  run().catch(function (e) { ok('The test itself ran to the end', false, e && e.message); }).then(function () {
    var out = document.createElement('pre'); out.id = 'zz_result'; out.textContent = JSON.stringify(R); document.body.appendChild(out);
  });
})();
