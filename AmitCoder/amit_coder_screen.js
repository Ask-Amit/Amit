/* amit_coder_screen.js v0.59 (2026-12-26): from the outside review of the dictation code. (1) One failed request for microphone words no longer switches the microphone off: it is retried twice (0.8 s apart) before the microphone is stopped with the message. (2) A held Enter (key repeat) and an Enter that finishes an input-method composition no longer send. (3) The cleanup of the late words after Enter is tied to the Helper finishing the phrase (0.7 s after it answers; 6 s at most), not a fixed 2.5 s that could end before the Helper's 3 s finish. (4) A reconnect timer still waiting is cancelled when the person switches the microphone themselves. (5) A gap in the microphone events (the Helper kept only its newest 300) is shown as a note. (6) When Enter had to wait for the last words for more than a second, the status line says how long it took, so a slow Enter can be measured. Was v0.58 (2026-12-26): from the outside code review. (1) The Action Needed panel looked its parts up with document.getElementById, so two benches showing a card at the same time wrote into the first one's elements: aq() now looks inside THIS bench. (2) Closing a bench now also stops its working-status timer and any screen-capture polling, removes the keyboard and page-hide listeners it added to the page, and unsubscribes from the connection state, so nothing of a closed bench keeps running. (3) A bench in the background no longer runs its display timers (meter, session line, message-box size check); they refresh when it becomes the open bench again. Was v0.57 (2026-12-26, the owner): the Details panel now runs the FULL height of the right side of the conversation (from the top down to just above the message box) instead of a box capped at 62% of it, so far more of the steps can be read at once; it still scrolls inside and Minimize still puts it away. Was v0.56 (2026-12-26): ENTER SENDS AT ONCE with the microphone on. Before, if a phrase was still being spoken Enter first asked the Helper to finish it and waited (0.4 s plus the Helper’s answer, up to 3 s) so the last words would not be left behind. Now Enter sends whatever is in the box right away (the words still being spoken are already shown in it), asks the Helper to finish the phrase in the background, and drops that phrase’s late words so they cannot appear in the next message. The cost: the last half-second of speech may be missing from the message just sent. Was v0.34 (2026-12-26, the owner): the Workshop’s second header is now the same height as the Setup page’s: the Project and Focus words are 14 px and 13 px (were 28 and 20) and the two buttons are smaller, so the header no longer grows taller than the other page’s. Was v0.33 (2026-12-26): closing the open bench left its Project and Focus boxes behind in the page header, so the next bench’s boxes showed under them (a double header). destroy() now takes them out too, and the header keeps only the open bench’s boxes. Was v0.32 (2026-12-25, Ryan): PARALLEL BENCHES. build(name) is now a FACTORY: every bench is one instance made from this one builder, with its own conversation, boxes, question panel and engine (the Helper runs a copy of the same engine file per bench, asked with ?b=name); the main bench is name ''. A small manager at the bottom keeps the tabs (add, close, switch). Switching a tab only shows or hides an instance: nothing stops, so a bench keeps working in the background. The preferences, the microphone and the usage ring are shared. Was v0.31 (2026-12-25, Ryan): in the answer panel Enter sends the answer (Shift+Enter is a new line) and a right-click sends it too, the same as Send my answer. Was v0.30 (2026-12-25, Ryan): benches in tabs like VS Code sessions - choose a tab to open that bench’s conversation, + adds a blank bench, the cross closes one; each tab is named by its focus. One conversation runs at a time. Was v0.29 (2026-12-25, Ryan): the Focus box no longer goes blank when you speak or click away after typing it: the focus is saved to the bench when you leave the box or pause typing, and an update from the engine that has no focus yet can no longer clear words you typed. Was v0.28 (2026-12-25, Ryan): the question panel on the right uses the same font as the chat (the page font, not Georgia) and smaller sizes and spacing so more fits. Was v0.27 (2026-12-25): while a question is asked in the split on the right, the separate "Waiting for you" box is hidden (it was a second place saying the same thing), and the microphone note no longer says "question window".
   Was v0.26 (2026-12-25): Enter with the microphone on sends at once only when no phrase is still being spoken (v0.25 tested a variable that is never filled, so a phrase still being spoken was sent early and its last words reappeared unsent); otherwise it collects the last words first and waits 0.4 s.
   Was v0.25 (2026-12-25): questions are asked inside the page's own split (right half), not in a separate window; the window only opens if this page is not open. The Enter key no longer waits: with the microphone on it sends at once when words are typed and none are being spoken (otherwise it waits about 0.25 s, not 0.7 s).
   Was v0.24 (2026-12-25): the Project list opens from the LEFT edge of the Project box (it was pinned to the right edge, so on a narrow box it ran behind the sidebar and could not be seen or chosen from, and the typed words were wiped when the box lost focus). The Project and Focus boxes no longer shrink to a sliver on a narrow window: they keep their size and the header wraps the buttons below instead.
   Was v0.23 (2026-12-06): the bench's bottom row is cleaner. The thin bar above the conversation is gone. The camera and Send buttons are gone from the row (kept hidden so their code is unchanged; Show Amit has its own button, and Enter sends). The message box looks like the person's own message bubble, is one line tall like the round buttons, and grows a line at a time as the person types. Enter now always sends: with the microphone on, Enter used to cut the dictation and wait for the Helper to answer, and if it never did, Enter stayed dead; it now gives up waiting after 3 seconds.
   Was v0.22 (2026-12-06): colours of the bench. The conversation area is the lighter blue (the page's surface colour), so Amit's replies sit on it; the person's messages and the message box are the darker blue of the page backdrop.
   Was v0.21 (2026-12-06): the "Connected to <computer>. Claude Code reports its details after your first message." line is gone from the bench (the computer name is already at the top of the screen); the line still appears for a problem (signed out, not connected).
   Also v0.21: the conversation reads as a dialogue. The person's messages are indented to the right, Amit's replies sit on the left, and the Details button is on the same line as Amit's reply at the far right (a clock while Amit works, an "i" when finished). Clicking it opens a Details window over the conversation that can be minimized; the conversation itself no longer holds the steps.
   Was v0.20 (2026-12-06): the "Model: ... permission mode: ... API key in use" line is off the bench. The model and permission mode now show in the box around the usage gauge in the side bar (the API key part is gone). 
   Was v0.19 (2026-12-06): the 5-hour and weekly meters and the session line are off the bench. The same readings now feed the usage gauge in the bottom-left corner of the page (amit_coder_gauge.js, AmitCoderGauge.set). The old rows are kept hidden so the code that fills them is unchanged.
   Was v0.18 (2026-12-06): "Permissions for this session" is no longer shown on the bench: every session uses the set chosen on Overview > Permissions (the row is kept hidden so it still loads and sends that set to the engine); New session, Sessions and Resume last are gone from the screen (kept hidden so the code that runs them is unchanged). Two Helper bar buttons press them: Previous sessions (opens the list) and Resume last (engine press keys 'sessions' and 'resume'). New session has no button now (Ryan: get rid of it).
   Was v0.17 (2026-12-06): the five buttons under the message box (Save and wrap up, Study Scripture, Talk with Amit, What apps are there?, Helper release rules) are gone from this page. Four of them are Amit Helper bar buttons in the Workshop profile; the Helper passes a press to the engine, the engine to this page (a 'press' event), and this page sends it exactly as its own button did. Talk with Amit was dropped (Ryan: Ask Amit already does it).
   Was v0.16 (2026-12-06): Model, Effort, Setup, how often to ask and how to explain moved out of the top of the screen into Overview > Settings; the Project and Topic boxes moved into the Coding page header (AmitCoderScreen.place does the moving; the same elements, so nothing else changed).
   Was v0.14 (2026-11-29): the microphone comes back when the reply is finished (or after 8 quiet seconds while still working),
   and a question that arrives while it is turning on cancels that.
   Was v0.13 (2026-11-29): the microphone is off while a question waits and comes back after the last one, with the cursor in the message box.
   Was v0.12 (2026-11-29): after an answer in the question window the cursor goes back to the message box.
   Was v0.11 (2026-11-29): questions and approvals are answered in the Amit Question window; the card shows here only if needed.
   Was v0.10 (2026-11-28): permission sets per session.
   Was v0.08 (2026-11-27): attachments in a message: screen capture through Show Amit, add files, paste or drag them in.
   Was v0.07: the microphone reconnects by itself; a running job is picked up after a refresh; an old page says so.
   Was v0.06: messages can be sent while Amit works; a status box that never looks locked up; new projects are found.
   Was v0.05: spoken words appear in the box as they are said; a job can no longer stay locked after a restart.
   Was v0.04: the cursor goes into the message box before the microphone starts.
   Was v0.03: a microphone and a speaker that stay on until turned off.
   Was v0.02: permission levels and plain-language approval cards.
   Was v0.01 - the working screen of Amit Coder (the Coding page).
   Carried over from the round-trip test (RoundTripTest\page.html). The one difference: it talks to the person's computer only
   through AmitCoderLink (amit_coder_link.js), which goes through the shared Amit Helper.
   AmitCoderScreen.mount(element) puts the screen on a page. The same screen is moved if the page is rebuilt, so nothing is lost. */
(function () {
  'use strict';
  if (window.AmitCoderScreen) return;

  var CSS = `
#cd{flex:1;min-height:0;display:flex;flex-direction:column;position:relative;font-size:15px;line-height:1.5;color:var(--amit-text,#f0e8d0)}
/* each bench sits in its own wrapper; it must fill the panel, or the conversation stays at its minimum height and the message box floats near the top */
.cd-bench-host{flex:1;min-height:0;display:flex;flex-direction:column}
.cd-bench-host[hidden]{display:none}
#cd button,#cd select,#cd textarea,#cd input,#cd-prefs button,#cd-prefs select,#cd-where button,#cd-where input{font:inherit;color:inherit}
#cd button,#cd select,#cd-prefs button,#cd-prefs select{background:#0f2338;border:1px solid rgba(201,168,76,.55);border-radius:6px;padding:4px 11px;cursor:pointer}
#cd button:disabled,#cd-prefs button:disabled{opacity:.4;cursor:default}
#cd-prefs{color:var(--amit-text,#f0e8d0);display:flex;flex-direction:column;gap:14px;font-size:14px}
#cd-prefs .prefrow{display:flex;gap:14px;flex-wrap:wrap;align-items:center}
#cd-prefs [hidden],#cd-where [hidden]{display:none!important}
#cd .gold{background:#c9a84c;color:#09141f;font-weight:700}
#cd .cd-top{display:flex;gap:10px;align-items:center;flex-wrap:wrap}
#cd-info{font-size:12.5px;opacity:.75;width:100%}
#cd-info:empty{display:none}
#cd-info:not(:empty){padding:7px 12px;background:#0f2338;border-bottom:1px solid rgba(201,168,76,.4)}
#cd-meter{width:100%;display:flex;gap:18px;flex-wrap:wrap;align-items:center;font-size:13.5px}
#cd .m{display:flex;gap:8px;align-items:center}
#cd .m u{display:inline-block;width:130px;height:9px;border-radius:5px;background:#09141f;overflow:hidden;text-decoration:none}
#cd .m u i{display:block;height:100%;width:0;background:#50d78c}
#cd .m small,#cd-age{opacity:.6;font-size:12px}
#cd-sess,#cd-where{width:100%;font-size:13.5px}
#cd-where{display:flex;gap:10px;align-items:center;flex-wrap:wrap;color:#9be8bf}
.detail-head #cd-where{width:100%;justify-content:space-between;flex-wrap:wrap;text-transform:none;letter-spacing:0}
#cd-where .who,#cd-where .acts{display:flex;align-items:center;gap:10px;min-width:0}
#cd-where .who{flex-wrap:wrap}
.detail-head #cd-where .who #cd-project,.detail-head #cd-where .who #cd-topic{flex:none}
#cd-where .acts{flex:none}
/* the Project and Focus boxes are the bench's header: large, gold, on the left (2026-12-07). Empty = a box to fill in; set = the words themselves. */
.detail-head #cd-where .who #cd-project{font-size:14px!important}
.detail-head #cd-where .who #cd-topic{font-size:13px!important}
.detail-head #cd-where .who #cd-project,.detail-head #cd-where .who #cd-topic{font:700 14px/1.2 Cinzel,Georgia,serif;letter-spacing:.07em;text-transform:uppercase;color:#e8c56a;background:transparent;border:1px solid transparent;border-bottom-color:rgba(201,168,76,.35);border-radius:6px;padding:1px 8px;max-width:42vw;outline:none;min-width:7ch}
.detail-head #cd-where .who #cd-project:placeholder-shown,.detail-head #cd-where .who #cd-topic:placeholder-shown{border-color:rgba(201,168,76,.75);background:rgba(0,0,0,.18)}
.detail-head #cd-where .who #cd-project::placeholder,.detail-head #cd-where .who #cd-topic::placeholder{color:rgba(232,197,106,.5);text-transform:none;letter-spacing:.03em;font-weight:600}
.detail-head #cd-where .who #cd-project:focus,.detail-head #cd-where .who #cd-topic:focus{border-color:#e8c56a;background:rgba(0,0,0,.28)}
#cd-where .who .dash{font:700 14px/1 Cinzel,Georgia,serif;color:#e8c56a}
.detail-head #cd-where .acts button{padding:1px 12px!important;font-size:12px!important;line-height:1.3}
.detail-head #cd-where-text{max-width:340px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
#cd-where.ask-name{color:#ffd36b}
#cd .combo,#cd-where .combo{position:relative}
#cd-where .acts #cd-contvis{background:#c9a84c;color:#09141f;font-weight:700;border:1px solid #e8c56a;border-radius:6px;padding:4px 12px;cursor:pointer;white-space:nowrap}
#cd-where .acts #cd-contvis:hover{background:#e8c56a}
#cd-where .acts #cd-contvis:disabled{opacity:.45;cursor:default}
#cd-drop{position:absolute;left:0;top:100%;z-index:30;min-width:240px;max-height:300px;overflow:auto;background:#0f2338;border:1px solid #c9a84c;border-radius:6px;color:#f0e8d0}
#cd-drop div{padding:4px 10px;cursor:pointer}
#cd-drop div.on,#cd-drop div:hover{background:#2a4a6e}
#cd-project,#cd-find,#cd-topic{background:#050b12;border:1px solid rgba(201,168,76,.55);border-radius:6px;padding:3px 8px}
#cd-topic{width:220px}
#cd-tip{display:none;width:calc(100% - 24px);margin:7px 12px;gap:12px;align-items:center;flex-wrap:wrap;background:#33280f;border:1px solid #e8be46;border-radius:8px;padding:6px 10px;font-size:13.5px}
#cd-log{flex:1;min-height:120px;display:flex;gap:0;overflow:hidden}
#cd-logmsgs{flex:1 1 100%;min-width:0;overflow:auto;padding:12px;background:var(--card-head,#0f2338)}
#cd-log.split #cd-logmsgs{flex:1 1 50%}
#cd-action{flex:1 1 50%;min-width:0;overflow:auto;border-left:2px solid rgba(201,168,76,.4)}
#cd-past{position:absolute;inset:0;background:rgba(4,10,18,.97);z-index:9;display:flex;flex-direction:column;padding:14px}
#cd [hidden]{display:none!important}
#cd-past-bar{display:flex;gap:10px;flex-wrap:wrap;margin-top:10px;align-items:center}
#cd-list{flex:1;overflow:auto;margin-top:10px}
#cd-list button{display:block;width:100%;text-align:left;margin-bottom:6px;padding:8px 12px}
#cd-list small{display:block;opacity:.65;font-size:12px}
#cd .row{display:flex;gap:9px;margin-bottom:7px}
#cd .what{flex:1;min-width:0}
#cd .row.mine{justify-content:flex-end}
#cd .row.mine .what{flex:0 1 auto;max-width:80%}
#cd .what.pending{opacity:.55;font-style:italic}
#cd .row.amit .work-btn{margin-left:auto;flex:none;align-self:flex-start;white-space:nowrap}
#cd .work-btn.finished i{display:inline-flex;align-items:center;justify-content:center}
#cd .work-btn.finished i::after{content:"i";position:static;width:auto;height:auto;background:none;transform:none;animation:none;font:700 11px Georgia,serif;color:#e8c56a}
#cd-details{position:absolute;right:14px;top:8px;bottom:96px;width:min(640px,64%);display:flex;flex-direction:column;background:#0b1a2b;border:2px solid #c9a84c;border-radius:10px;box-shadow:0 12px 34px rgba(0,0,0,.6);z-index:9}
#cd-details .dhead{display:flex;align-items:center;gap:10px;padding:7px 12px;border-bottom:1px solid rgba(201,168,76,.4);font-weight:700;color:#e8c56a}
#cd-details .dhead button{margin-left:auto}
#cd-details .dbody{overflow:auto;padding:10px 12px;flex:1;min-height:0}
#cd .you{background:var(--bg,#09141f);border:1px solid rgba(201,168,76,.22);border-radius:8px;padding:7px 11px;white-space:pre-wrap}
#cd .say{white-space:pre-wrap;word-break:break-word}
#cd .think{white-space:pre-wrap;opacity:.65;font-style:italic;border-left:3px solid #6b6f86;padding-left:9px}
#cd .quiet{font-size:12.5px;opacity:.65}
#cd .err{color:#ff9d8a;font:12.5px Consolas,monospace;white-space:pre-wrap}
#cd details{background:#0d1d2f;border:1px solid #1f3a56;border-radius:8px;padding:5px 10px}
#cd summary{cursor:pointer;word-break:break-all}
#cd pre{white-space:pre-wrap;word-break:break-word;font:12.5px/1.45 Consolas,monospace;background:#050b12;padding:7px;border-radius:5px;margin-top:6px;max-height:320px;overflow:auto}
#cd .permit{border:2px solid #e8c56a;border-radius:10px;padding:10px;background:#201d12}
#cd .permit button{margin:8px 8px 0 0}
#cd-perm{width:100%}
#cd-levels{width:100%;display:flex;gap:6px;flex-wrap:wrap;align-items:center;font-size:13.5px}
#cd-levels button.on{background:#c9a84c;color:#09141f;font-weight:700;opacity:1}
#cd-understand{width:100%;display:flex;gap:6px;flex-wrap:wrap;align-items:center;font-size:13.5px}
#cd-understand button.on{background:#c9a84c;color:#09141f;font-weight:700;opacity:1}
#cd-level-text{width:100%;font-size:12.5px;opacity:.8}
#cd .permit h3{margin:0 0 6px;font-size:17px}
#cd .permit p{margin:3px 0}
#cd .permit .k{color:#e8c56a;font-weight:600}
#cd .permit .warn{margin-top:8px;background:#2c1a12;border:1px solid #ffb08a;color:#ffb08a;border-radius:8px;padding:7px 10px}
#cd .permit .heads{margin-top:8px;border:1px solid #7fb6e8;background:#12222f;color:#cfe6fa;border-radius:8px;padding:7px 10px}
#cd .permit .more{background:none;border:0;text-decoration:underline;opacity:.75}
#cd .permit .once{font-size:12px;opacity:.65;margin-top:7px}
#cd .done{font-size:12.5px;opacity:.7;white-space:pre-wrap}
#cd .work-btn{display:inline-flex;align-items:center;gap:9px;font:13.5px Consolas,monospace;color:#e8c56a}
#cd .work-btn i{width:16px;height:16px;border:2px solid #e8c56a;border-radius:50%;position:relative}
#cd .work-btn i::after{content:"";position:absolute;left:5px;top:1px;width:2px;height:5px;background:#e8c56a;transform-origin:50% 100%;animation:cdhand 1s linear infinite}
@keyframes cdhand{to{transform:rotate(360deg)}}
#cd .behind{margin:0 0 9px;border-left:3px solid #2b4a6b;padding-left:10px}
#cd .extras{border-top:1px solid rgba(201,168,76,.4);padding:7px 12px 0;display:flex;gap:8px;flex-wrap:wrap}
#cd .extras button.used{background:#3a3320;border-color:#e8c56a}
#cd-pics{display:flex;gap:10px;flex-wrap:wrap;align-items:center;padding:9px 12px 0;font-size:13.5px}
#cd-pics .pic{position:relative}
#cd-pics img{height:70px;max-width:160px;object-fit:cover;border:1px solid #c9a84c;border-radius:6px;display:block}
#cd-pics .doc,#cd .you .doc{display:block;border:1px solid #c9a84c;border-radius:6px;padding:7px 14px;font-size:13px;word-break:break-all}
#cd-pics .pic button{position:absolute;top:-8px;right:-8px;width:22px;height:22px;padding:0;border-radius:50%;line-height:1}
#cd .you img{display:block;max-height:140px;max-width:100%;margin-top:6px;border-radius:6px}
#cd .you .doc{margin-top:6px}
#cd .compose{padding:8px 12px 10px;display:flex;gap:9px;align-items:flex-end}
#cd-status{margin:6px 12px 0;border:2px solid;border-radius:10px;padding:8px 11px}
#cd-status.work{border-color:#50d78c;background:#0f2a1f}
#cd-status.you,#cd-status.slow{border-color:#e8be46;background:#33280f}
#cd-status.stop{border-color:#ff8b73;background:#2c1a12}
#cd-status .head{display:flex;gap:10px;align-items:center;font-weight:700}
#cd-status .head span:last-child{margin-left:auto;font:13px Consolas,monospace;opacity:.85}
#cd-status i{width:11px;height:11px;flex:none;border-radius:50%;background:#e8be46}
#cd-status.work i{background:#50d78c;animation:cdpulse 1s infinite}
#cd-status.stop i{background:#ff8b73;border-radius:2px}
@keyframes cdpulse{50%{opacity:.25}}
#cd-status-more{font-size:13px;opacity:.85}
#cd-status-acts{display:flex;gap:8px;flex-wrap:wrap;margin-top:6px}
#cd-status-acts:empty{display:none}
#cd-newer{padding:7px 12px;background:#33280f;border-bottom:1px solid #e8be46;display:flex;gap:10px;flex-wrap:wrap;align-items:center;font-size:13.5px}
#cd-voice{padding:5px 12px 0;font-size:13.5px;color:#50d78c;display:flex;gap:10px;align-items:center;flex-wrap:wrap}
#cd-voice b{font-weight:600}
#cd .compose button.round{width:38px;height:38px;flex:none;border-radius:50%;padding:0;display:flex;align-items:center;justify-content:center}
#cd .compose button.round.on{background:#50d78c;border-color:#50d78c;color:#06210f;opacity:1}
#cd-box.listening{border:2px solid #50d78c;box-shadow:0 0 0 3px rgba(80,215,140,.2)}
#cd-box{flex:1;box-sizing:border-box;background:var(--bg,#09141f);border:1px solid rgba(201,168,76,.3);border-radius:8px;padding:7px 11px;line-height:1.5;height:38px;min-height:38px;max-height:200px;resize:none;overflow-y:hidden}

/* ---- ACTION NEEDED panel (right half of the bench's own conversation area,
   never a separate pop-up window). Cream/blue, the reverse of the bench's own
   dark colours, so it reads as a clearly different kind of thing on the page. ---- */
#cd-action .act-x{position:sticky;top:0;height:0;text-align:right;z-index:6}#cd-action .act-x button{position:relative;margin:8px 10px 0 0;font-family:Arial,sans-serif;font-size:11px;font-weight:700;border-radius:14px;padding:4px 11px;cursor:pointer;border:1px solid #8a7f5e;background:#f5f0e6;color:#5a5036}#cd-action .act-x button:hover{background:#2a4d8f;border-color:#2a4d8f;color:#f5f0e6}
#cd-action .qp{padding:12px 16px;font-family:var(--amit-font-body,'Crimson Pro',Georgia,serif)}
#cd-action .qp h3{font:700 12px/1.2 var(--amit-font-body,'Crimson Pro',Georgia,serif);letter-spacing:.06em;text-transform:uppercase;color:#2a4d8f;margin:0 0 6px}
#cd-action .qp-q{font-size:16px;line-height:1.35;margin:8px 0 6px;font-weight:700}
#cd-action .qp-opt{display:block;width:100%;text-align:left;margin:4px 0;padding:6px 10px;border:1.5px solid #2a4d8f;border-radius:8px;background:#fff;color:#1b2a4a;font:14px/1.3 var(--amit-font-body,'Crimson Pro',Georgia,serif);cursor:pointer}
#cd-action .qp-opt small{display:block;font-size:12px;color:#4a5a7a;margin-top:1px}
#cd-action .qp-opt:hover{background:#eaf0fb}
#cd-action .qp-opt.on{background:#c9a84c;border-color:#8a6d1f}
#cd-action .qp-other{width:100%;box-sizing:border-box;margin-top:4px;padding:6px 10px;border:1.5px dashed #2a4d8f;border-radius:8px;font:14px var(--amit-font-body,'Crimson Pro',Georgia,serif);min-height:36px;resize:vertical;background:#fffdf7;color:#1b2a4a}
#cd-action .qp-go{margin-top:10px;padding:8px 18px;border:0;border-radius:8px;background:#2a4d8f;color:#fff;font:700 14px var(--amit-font-body,'Crimson Pro',Georgia,serif);cursor:pointer}
#cd-action .qp-go:disabled{opacity:.4;cursor:default}
#cd-action{background:#f5f0e6;color:#1b2a4a;font-family:Georgia,'Crimson Pro',serif;padding:0}
#cd-action .act-card{padding:20px 22px}
#cd-action .act-hey{font-family:Arial,sans-serif;font-weight:700;font-size:17px;color:#2a4d8f;margin:0 0 4px}
#cd-action .act-need{font-size:13.5px;line-height:1.55;margin:0 0 12px}
#cd-action .act-why{display:none;background:#eee7d6;border-left:4px solid #c9a84c;padding:10px 13px;border-radius:6px;font-size:12.5px;line-height:1.55;margin-bottom:12px}
#cd-action .act-why.open{display:block}
#cd-action .act-ask{font-size:13.5px;line-height:1.55;margin:0 0 8px;font-weight:600}
#cd-action .act-copybox{position:relative;background:#11192b;color:#dfe8ff;font-family:Consolas,monospace;font-size:11.5px;line-height:1.5;border-radius:8px;padding:14px 42px 14px 14px;white-space:pre-wrap;max-height:180px;overflow:auto;margin-bottom:14px}
#cd-action .act-copybtn{position:absolute;top:8px;right:8px;background:#c9a84c;color:#1a1510;border:none;border-radius:6px;padding:5px 9px;font-size:10.5px;font-weight:700;cursor:pointer;font-family:Arial,sans-serif}
#cd-action .act-copybtn.done{background:#2e7d4f;color:#fff}
#cd-action .act-btnrow{display:flex;gap:8px;justify-content:flex-end}
#cd-action button.act-pill{font-family:Arial,sans-serif;font-size:12px;font-weight:700;border-radius:18px;padding:7px 15px;cursor:pointer;border:2px solid #2a4d8f;background:transparent;color:#2a4d8f}
#cd-action button.act-pill:hover{background:#2a4d8f;color:#f5f0e6}
#cd-action button.act-pill.act-solid{background:#2a4d8f;color:#f5f0e6}
#cd-action button.act-pill.act-solid:hover{background:#1b2a4a}
#cd-action .act-thanks{display:none;text-align:center;padding:40px 16px}
#cd-action .act-thanks.show{display:flex;flex-direction:column;align-items:center;justify-content:center;height:100%}
#cd-action .act-thanks .act-check{font-size:36px;color:#2e7d4f}
#cd-action #act-walk{display:none;flex-direction:column;height:100%}
#cd-action #act-walk.show{display:flex}
#cd-action .act-walk-top{padding:14px 20px 10px;border-bottom:1px solid #d8cfb0}
#cd-action .act-walk-top h2{font-family:Arial,sans-serif;font-size:13px;color:#2a4d8f;margin:0 0 8px}
#cd-action .act-helprow{display:flex;align-items:center;gap:8px;margin-bottom:8px;flex-wrap:wrap}
#cd-action .act-helprow span{font-family:Arial,sans-serif;font-size:10px;color:#8a7f5e;font-weight:700;letter-spacing:.03em}
#cd-action .act-helpbtn{font-family:Arial,sans-serif;font-size:10.5px;font-weight:700;border-radius:12px;padding:3px 10px;cursor:pointer;border:1px solid #cfc4a0;color:#8a7f5e;background:#eee7d6}
#cd-action .act-helpbtn.act-active{background:#2a4d8f;border-color:#2a4d8f;color:#f5f0e6}
#cd-action .act-dots{display:flex;gap:6px}
#cd-action .act-dot{width:22px;height:22px;border-radius:50%;background:#eee7d6;border:2px solid #cfc4a0;display:flex;align-items:center;justify-content:center;font-family:Arial,sans-serif;font-size:11px;font-weight:700;color:#8a7f5e}
#cd-action .act-dot.act-done{background:#2e7d4f;border-color:#2e7d4f;color:#fff}
#cd-action .act-dot.act-current{background:#2a4d8f;border-color:#2a4d8f;color:#f5f0e6}
#cd-action .act-walk-main{flex:1;padding:16px 20px;overflow:auto}
#cd-action .act-stepcount{font-family:Arial,sans-serif;font-size:10.5px;color:#8a7f5e;margin-bottom:5px;font-weight:700;letter-spacing:.03em}
#cd-action .act-steplabel{font-weight:700;font-size:14.5px;margin-bottom:6px}
#cd-action .act-stepbody{font-size:12.5px;line-height:1.55;margin-bottom:10px}
#cd-action .act-steplinks{display:flex;gap:6px;flex-wrap:wrap;margin-bottom:8px}
#cd-action .act-steplinks a,#cd-action .act-steplinks button{font-family:Arial,sans-serif;font-size:10.5px;font-weight:700;border-radius:12px;padding:5px 11px;cursor:pointer;border:1px solid #2a4d8f;color:#2a4d8f;background:transparent;text-decoration:none}
#cd-action .act-steplinks a:hover,#cd-action .act-steplinks button:hover{background:#2a4d8f;color:#f5f0e6}
#cd-action .act-further{display:none;background:#eee7d6;border-radius:6px;padding:8px 10px;font-size:11px;margin-bottom:8px;line-height:1.5}
#cd-action .act-further.open{display:block}
#cd-action .act-showme-note{display:none;font-size:11px;color:#6b6245;font-style:italic;margin-bottom:8px}
#cd-action .act-showme-note.show{display:block}
#cd-action .act-ahead{margin-top:8px;border-top:1px dashed #cfc4a0;padding-top:10px}
#cd-action .act-ahead h3{font-family:Arial,sans-serif;font-size:10.5px;color:#8a7f5e;margin:0 0 6px;letter-spacing:.03em}
#cd-action .act-ahead-item{font-size:11px;line-height:1.55;margin-bottom:3px}
#cd-action .act-ahead-item b{color:#2a4d8f}
#cd-action .act-checklist{list-style:none;margin:0 0 10px;padding:0}
#cd-action .act-checklist li{padding:7px 0;border-bottom:1px dashed #e2d9bc}
#cd-action .act-checklist li:last-child{border-bottom:none}
#cd-action .act-cline{display:flex;align-items:flex-start;gap:8px}
#cd-action .act-checkdot{width:16px;height:16px;min-width:16px;border-radius:4px;border:2px solid #b9ac85;margin-top:2px;cursor:pointer;display:flex;align-items:center;justify-content:center;font-size:10px;color:#fff;font-weight:700}
#cd-action .act-checkdot.act-done{background:#2e7d4f;border-color:#2e7d4f}
#cd-action .act-checklist li.act-done .act-ctext{text-decoration:line-through;color:#9a8f6f}
#cd-action .act-ctext{flex:1}
#cd-action .act-eyebtn-line{width:22px;height:22px;min-width:22px;border:none;background:none;cursor:pointer;display:flex;align-items:center;justify-content:center;color:#8a6d1f;padding:0}
#cd-action .act-eyebtn-line:hover{color:#2a4d8f}
#cd-action .act-eyebtn-line svg{width:22px;height:22px}
#cd-action .act-fallback-note{font-size:10.5px;color:#8a7f5e;font-family:Arial,sans-serif;line-height:1.5;max-width:220px}
#cd-action .act-remindlink{background:none;border:none;color:#2a4d8f;text-decoration:underline;font-size:11px;cursor:pointer;font-family:Arial,sans-serif;padding:0;margin:4px 0 0 24px;display:block}
#cd-action .act-remindbox{display:none;margin:5px 0 0 24px;background:#eee7d6;border-radius:6px;padding:8px 10px;font-size:11px;line-height:1.5}
#cd-action .act-remindbox.open{display:block}
#cd-action .act-remindbox .act-methodbtn{display:inline-flex;align-items:center;gap:6px;background:#2a4d8f;color:#f5f0e6;border:none;border-radius:14px;padding:5px 12px;font-size:11px;font-weight:700;font-family:Arial,sans-serif;cursor:pointer;margin-top:5px}
#cd-action .act-insert{margin:5px 0 0 24px;background:#fff4de;border-left:3px solid #c9a84c;padding:7px 9px;border-radius:5px;font-size:11px;display:none}
#cd-action .act-insert.show{display:block}
#cd-action .act-walk-bottom{padding:12px 20px;border-top:1px solid #d8cfb0;display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap}
#cd-action .act-verify{font-size:11px;color:#2a4d8f}
#cd-action .act-rightgroup{display:flex;align-items:center;gap:10px}
`;

  var HTML = `
<div id="cd-prefs">
<div class="prefrow">
  <label>Model <select id="cd-model"><option value="">my default</option><option value="opus">opus</option><option value="claude-sonnet-5-5">Sonnet 5.5</option><option value="sonnet">sonnet</option><option value="haiku">haiku</option></select></label>
  <label>Effort <select id="cd-effort"><option value="">my default</option><option>low</option><option>medium</option><option>high</option></select></label>
  <label>Setup <select id="cd-hooks"><option value="light">light (buttons)</option><option value="full">my full setup</option></select></label>
</div>
  <div id="cd-levels"><b>How often should Amit ask you?</b><button data-lv="0" disabled>Ask me everything</button><button data-lv="1" disabled>Ask me some things</button><button data-lv="2" disabled>Ask me very little</button><div id="cd-level-text">Your choice appears when your computer is connected.</div></div>
  <div id="cd-understand"><b>How should Amit explain things to you?</b><button data-un="0" disabled>Plain words</button><button data-un="1" disabled>Some experience</button><button data-un="2" disabled>Technical / coder</button></div>
</div>
<div class="cd-top">
  <div id="cd-held" hidden><button id="cd-past-open" title="Open or continue an earlier session">📂 Sessions</button><button id="cd-resume">Resume last</button><div id="cd-perm"></div><button id="cd-cap" class="round" title="Screen capture: opens Show Amit. Press Capture, mark it up, then Send to Amit. The picture lands here." aria-label="Screen capture">📷</button><button id="cd-send" class="gold">Send</button><div id="cd-meter"><span class="m" id="cd-m-five_hour"><b>5-hour</b><u><i></i></u><span>waiting for the first message</span><small></small></span><span class="m" id="cd-m-seven_day"><b>Week</b><u><i></i></u><span>waiting</span><small></small></span><span id="cd-age"></span></div><div id="cd-sess"></div></div>
  <div id="cd-where"><span class="who"><span class="combo"><input id="cd-project" placeholder="Project" title="The project of this bench. Type to find it, then choose it." autocomplete="off"><div id="cd-drop" hidden></div></span><span class="dash">–</span><input id="cd-topic" placeholder="Focus" title="The part of the project this bench is working on, then Enter. It is added to the session name and the tab."></span><span class="acts"><button id="cd-contvis" class="gold" title="Pick up the most recent earlier bench: its project and focus come back by themselves, with its conversation, so you carry on where you left off.">Continue from last bench</button><span id="cd-where-text"></span></span></div>
  <div id="cd-tip"><span></span><button id="cd-tip-new" class="gold" title="Saves and wraps up (this uses Claude), then opens a new session">Save and start new session</button></div>
  <div id="cd-info">Looking for your computer…</div>
</div>
<div id="cd-newer" hidden><b>A newer version of this page is ready.</b> <button id="cd-newer-go" class="gold">Load it now</button> <span>A job that is running keeps going.</span></div>
<div id="cd-log"><div id="cd-logmsgs"></div><div id="cd-action" hidden></div></div>
<div id="cd-past" hidden><div><b style="color:#e8c56a">Earlier sessions</b> <button id="cd-past-close">Close</button></div><div id="cd-past-bar"><input id="cd-find" placeholder="find by name or words"><label>Sort <select id="cd-sort"><option value="new">newest first</option><option value="name">by project name</option></select></label></div><div id="cd-list"></div></div>
<div id="cd-details" hidden><div class="dhead"><span id="cd-details-title">Details</span><button id="cd-details-min" title="Minimize: the conversation stays as it is">Minimize</button></div><div class="dbody" id="cd-details-body"></div></div>
<div id="cd-status" role="status" hidden><div class="head"><i></i><span id="cd-status-title"></span><span id="cd-status-time"></span></div><div id="cd-status-more"></div><div id="cd-status-acts"></div></div>
<div id="cd-voice" hidden><b id="cd-voice-text"></b><button id="cd-hush" hidden>Stop reading</button></div>
<div id="cd-pics" hidden></div>
<div class="compose">
  <button id="cd-add" class="round" title="Attach a file from your computer: a picture, PDF, or text or code file (you can also paste or drag it in)" aria-label="Attach a file">＋</button><input id="cd-file" type="file" multiple hidden>
  <textarea id="cd-box" rows="1" placeholder="Type here and press Enter (Shift+Enter for a new line)"></textarea>
  <button id="cd-mic" class="round" title="Microphone: stays on until you turn it off. Enter or right-click sends." aria-label="Microphone" aria-pressed="false" disabled><svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"><rect x="9" y="3" width="6" height="11" rx="3"/><path d="M5 11a7 7 0 0 0 14 0M12 18v3M9 21h6"/></svg></button>
  <button id="cd-spk" class="round" title="Speaker: reads Amit\u2019s closing message and approval requests aloud" aria-label="Read answers aloud" aria-pressed="false" disabled><svg width="23" height="23" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 9v6h4l5 4V5L8 9H4z"/><path d="M16.5 8.5a5 5 0 0 1 0 7M19.5 6a9 9 0 0 1 0 12"/></svg></button>
  <button id="cd-stop" disabled>■ Stop</button>
</div>`;

  /* the benches that exist: name ('' = the main one) -> its instance. ACTIVE is the one on screen; WHERE_HOST is where the open bench's Project and Focus boxes go. */
  var INST = {}, ACTIVE = '', WHERE_HOST = null, PREFS_HOST = null;
  /* the version of the page without the preferences block: the preferences (model, effort, how often to ask) exist ONCE, in the main bench, and every bench reads them */
  var HTML_BENCH = HTML.slice(0, HTML.indexOf('<div id="cd-prefs">')) + HTML.slice(HTML.indexOf('<div class="cd-top">'));

  function build(name) {
    name = name || '';
    if (!document.getElementById('cd-style')) { var style = document.createElement('style'); style.id = 'cd-style'; style.textContent = CSS; document.head.appendChild(style); }
    var root = document.createElement('div'); root.id = 'cd'; root.innerHTML = name ? HTML_BENCH : HTML;   /* the id repeats across benches; every lookup goes through q() below */
    var partPrefs = root.querySelector('#cd-prefs'), partWhere = root.querySelector('#cd-where'), actAPI = null, dead = false, active = (name === ACTIVE), timers = [];
    var inst = { name: name, root: root, partPrefs: partPrefs, partWhere: partWhere };
    var LINK = name ? window.AmitCoderLink.forBench(name) : window.AmitCoderLink;
    var repeat = function (fn, ms) { var id = setInterval(function () { if (!dead && active) fn(); }, ms); timers.push(id); return id; };   /* cleared when the bench is closed; only the OPEN bench runs these display timers (setActive refreshes them when a bench is opened again) */
    var q = function (id) {   /* this bench's own part first; the preferences are shared (the main bench's); the Project and Focus boxes may be moved into the page header */
      if (id === 'where') return partWhere;
      return root.querySelector('#cd-' + id) || (partWhere && partWhere.querySelector('#cd-' + id)) || document.getElementById('cd-' + id);
    };
    var perms = function () { return window.AmitCoderPermsUI; };
    var link = function () { return LINK; };
    var extras = function () { return Array.prototype.slice.call(root.querySelectorAll('.extras button')); };
    var extra = 0, watch = null, run = null, blocks = {}, tools = {}, ready = false, wantNew = false, openedAt = Date.now();
    var secs = function (ms) { return (ms / 1000).toFixed(ms < 1000 ? 3 : 1); };
    var opts = function () { return { model: q('model').value, effort: q('effort').value, hooks: q('hooks').value }; };
    var store = function (k, v) { try { if (v === undefined) return JSON.parse(localStorage.getItem(k)); localStorage.setItem(k, JSON.stringify(v)); } catch (e) {} return null; };

    function controls() {
      var busy = !!(run && !run.over);
      q('send').disabled = !ready; q('stop').disabled = !busy;
      extras().forEach(function (b) { b.disabled = !ready || busy; });
      ['contvis', 'resume', 'past-open'].forEach(function (id) { q(id).disabled = !ready; });
    }
    function row(cls, text, t, onForm) {
      var l = q('logmsgs'), into = (!onForm && run && run.panel) ? run.panel : l, stick = l.scrollHeight - l.scrollTop - l.clientHeight < 60;
      var r = document.createElement('div'), w = document.createElement('div');
      r.className = 'row' + (cls === 'you' ? ' mine' : cls === 'say' ? ' amit' : ''); w.className = 'what ' + (cls || ''); if (text != null) w.textContent = text;
      r.appendChild(w); into.appendChild(r); if (stick) l.scrollTop = l.scrollHeight; return w;
    }
    // The form shows what was typed and the result. Everything in between sits behind one button with a running timer.
    function detailsButton() {
      var w = row('say', null, 0, true), r = w.parentNode, b = document.createElement('button'), i = document.createElement('i'), t = document.createElement('span'), p = document.createElement('div');
      w.classList.add('pending'); w.textContent = 'Working\u2026';
      b.className = 'work-btn'; t.textContent = 'Details'; b.append(i, t); p.className = 'behind';
      b.title = 'See what Amit did behind the scenes (opens a window you can minimize)';
      b.onclick = function () { openDetails(p, t); };
      r.appendChild(b); run.btn = b; run.label = t; run.panel = p; run.reply = w; q('logmsgs').scrollTop = q('logmsgs').scrollHeight;
    }
    // the steps live in a window over the conversation, not in it; minimizing puts it away and the dialogue carries on
    var shown = null;
    function openDetails(p, t) {
      var body = q('details-body'); body.textContent = ''; p.hidden = false; body.appendChild(p); shown = { p: p, t: t };
      q('details-title').textContent = t.textContent === 'Details' ? 'Details (Amit is working)' : t.textContent;
      q('details').hidden = false;
    }
    function closeDetails() { q('details').hidden = true; q('details-body').textContent = ''; shown = null; }

    /* ── ACTION NEEDED panel (Ryan, 2026-12-07): the right half of THIS bench's own
       conversation area, never a separate pop-up window. Built from the approved
       preview (Amit_CrossProgram_Action_Preview.html, version 9) and the real file
       it was ported to (AmitCrossProgramAction.html). Shows the one thing a signed-in
       person must do outside AmitCoder (paste SQL, change a setting elsewhere), at
       the help level THAT PERSON saved, read/written to cod_action_prefs under
       their own login.
       WIRED since v0.16 of the engine (2026-12-06): the engine tells Claude to end a reply with an amit-action block and actTake() below turns it into this panel.
       Its parts are found inside THIS bench's own screen (root), never document-wide, because every bench has its own copy of the same ids. */
    function aq(id) { return root.querySelector('#act-' + id); }
    var actState = { idx: 0, help: 'little', showAttempt: 0, lineAttempt: {}, cfg: null, userId: null };
    var ACT_EYE = '<svg viewBox="0 0 24 24" width="22" height="22" style="vertical-align:-6px" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z"/><circle cx="12" cy="12" r="3.4" fill="currentColor" stroke="none"/></svg>';
    var ACT_EYE_SMALL = '<svg viewBox="0 0 24 24" width="13" height="13" style="vertical-align:-2px" fill="none" stroke="currentColor" stroke-width="2"><path d="M1 12s4-7 11-7 11 7 11 7-4 7-11 7-11-7-11-7z"/><circle cx="12" cy="12" r="3"/></svg>';

    function actCardHtml(cfg) {
      return `
<div class="act-x"><button type="button" title="Close this panel" onclick="window.AmitCoderScreen.actCancel()">&#10005; Close</button></div>
<div class="act-card" id="act-mainCard">
  <div class="act-hey" id="act-heyLine">Hey ${cfg.personName || 'there'},</div>
  <p class="act-need">In order for me to do this, I need you to do something I physically cannot do.</p>
  <div class="act-why" id="act-whyBox">${cfg.why || ''}</div>
  <p class="act-ask" id="act-askLine">${cfg.ask || ''}</p>
  <div class="act-copybox" id="act-sqlBox"></div>
  <div class="act-btnrow">
    <button class="act-pill" onclick="window.AmitCoderScreen.actToggleWhy()">Explain</button>
    <button class="act-pill act-solid" onclick="window.AmitCoderScreen.actStartWalk()">Walk Through</button>
  </div>
</div>
<div id="act-walk">
  <div class="act-walk-top">
    <h2 id="act-walkTitle">${cfg.walkTitle || 'Running the update'}</h2>
    <div class="act-helprow">
      <span>HOW MUCH HELP:</span>
      <button class="act-helpbtn" id="act-helpLittle" onclick="window.AmitCoderScreen.actSetHelp('little')">Little</button>
      <button class="act-helpbtn" id="act-helpSome" onclick="window.AmitCoderScreen.actSetHelp('some')">Some</button>
      <button class="act-helpbtn" id="act-helpLot" onclick="window.AmitCoderScreen.actSetHelp('lot')">A lot</button>
      <span id="act-savedNote" style="font-weight:400;color:#9a8f6f;font-style:italic"></span>
    </div>
    <div class="act-dots" id="act-dots"></div>
  </div>
  <div class="act-walk-main" id="act-walkMain"></div>
  <div class="act-walk-bottom">
    <div class="act-fallback-note">If this isn't working, just tell me what's happening in the chat below &mdash; I'll help from here.</div>
    <div class="act-rightgroup">
      <div class="act-verify" id="act-verifyMsg"></div>
      <button class="act-pill act-solid" id="act-nextBtn" onclick="window.AmitCoderScreen.actNextStep()">Done &mdash; next step</button>
    </div>
  </div>
</div>
<div class="act-thanks" id="act-thanksCard">
  <div class="act-check">&#10003;</div>
  <p style="font-family:Arial,sans-serif;font-weight:700;font-size:14px">Thank you for doing that.</p>
  <p style="font-size:12px" id="act-thanksLine">${cfg.thanksLine || 'Now let me continue building it out.'}</p>
</div>`;
    }
    function actWithLink(text, s) {
      if (!s.link) return text;
      var anchor = '<a href="' + s.link.url + '" target="_blank" rel="noopener">' + s.link.text + '</a>';
      return text.indexOf('{{link}}') === -1 ? text + ' ' + anchor : text.replace('{{link}}', anchor);   /* a link Claude gives always shows, even when its wording left out the place for it */
    }
    function actRenderDots() {
      var d = aq('dots'); d.innerHTML = '';
      actState.cfg.steps.forEach(function (s, i) {
        var el = document.createElement('div');
        el.className = 'act-dot' + (i < actState.idx ? ' act-done' : i === actState.idx ? ' act-current' : '');
        el.textContent = i < actState.idx ? '✓' : (i + 1);
        d.appendChild(el);
      });
    }
    function actCorrection(attempt) {
      if (attempt === 1) return "Looks like that took you to the wrong spot. Click your browser's Back button, then try again.";
      if (attempt === 2) return "Still not quite it — this time try closing that tab completely and opening the link fresh, instead of using Back.";
      return "I'm not sure what's different about your screen from here. Please tell me in the chat below exactly what you see, and I'll walk you through it directly instead of guessing.";
    }
    function actRenderStep() {
      actRenderDots();
      var steps = actState.cfg.steps, s = steps[actState.idx], main = aq('walkMain');
      var ahead = steps.slice(actState.idx + 1).map(function (st, j) { return '<div class="act-ahead-item"><b>Step ' + (actState.idx + j + 2) + ':</b> ' + st.label + '</div>'; }).join('');
      var bodyHtml;
      if (actState.help === 'lot') {
        bodyHtml = '<ul class="act-checklist" id="act-checkList">' + s.lot.map(function (item, i) {
          var remindBtn = item.remind ? '<button class="act-remindlink" onclick="window.AmitCoderScreen.actToggleRemind(' + i + ')" id="act-remindlink' + i + '">I don\'t remember — remind me how I did this</button>' : '';
          var remindBox = item.remind ? '<div class="act-remindbox" id="act-remindbox' + i + '">' + item.remind.note + '<br><button class="act-methodbtn">' + item.remind.icon + ' Continue with ' + item.remind.method + '</button></div>' : '';
          return '<li id="act-cli' + i + '">' +
            '<div class="act-cline">' +
            '<div class="act-checkdot" onclick="window.AmitCoderScreen.actToggleCheck(' + i + ')" id="act-cdot' + i + '"></div>' +
            '<div class="act-ctext">' + actWithLink(item.text, s) + '</div>' +
            '<button class="act-eyebtn-line" title="See what you\'re doing" onclick="window.AmitCoderScreen.actShowMeLine(' + i + ')">' + ACT_EYE + '</button>' +
            '</div>' + remindBtn + remindBox +
            '<div class="act-showme-note" id="act-cshow' + i + '">Opening Show Amit here&hellip; paste what you see in the chat box below, and I\'ll check it with you.</div>' +
            '<div class="act-insert" id="act-insert' + i + '"></div></li>';
        }).join('') + '</ul>';
      } else {
        bodyHtml = '<div class="act-stepbody">' + actWithLink(actState.help === 'some' ? s.some : s.little, s) + '</div>';
      }
      main.innerHTML =
        '<div class="act-stepcount">STEP ' + (actState.idx + 1) + ' OF ' + steps.length + '</div>' +
        '<div class="act-steplabel">' + s.label + '</div>' + bodyHtml +
        (actState.help !== 'lot' ? '<div class="act-steplinks"><button onclick="window.AmitCoderScreen.actToggleFurther()">Explain further</button><button onclick="window.AmitCoderScreen.actShowMe()">' + ACT_EYE_SMALL + ' See what you\'re doing</button></div><div class="act-further" id="act-furtherBox">' + s.further + '</div>' : '') +
        '<div class="act-showme-note" id="act-showmeNote">Opening Show Amit on your half of the screen&hellip; paste what you see in the chat box below, and I\'ll check it with you.</div>' +
        '<div class="act-insert" id="act-genInsert"></div>' +
        (ahead ? '<div class="act-ahead"><h3>WHAT\'S STILL AHEAD (' + (steps.length - actState.idx - 1) + ' more)</h3>' + ahead + '</div>' : '');
      aq('nextBtn').textContent = actState.idx === steps.length - 1 ? "I'm finished" : 'Done — next step';
    }
    async function actLoadHelpPref() {
      try {
        var sess = await actDb().auth.getSession(), user = sess && sess.data && sess.data.session && sess.data.session.user;
        if (!user) return;
        actState.userId = user.id;
        var md = user.user_metadata || {}; actState.name = String(md.first_name || md.name || md.full_name || '').trim().split(/\s+/)[0];
        var r = await actDb().from('cod_action_prefs').select('help_level').eq('user_id', user.id).maybeSingle();
        if (r && !r.error && r.data && r.data.help_level) actState.help = r.data.help_level;
      } catch (e) { /* best-effort only; never blocks the panel */ }
    }
    // Saves run one at a time, in click order, and each one writes the NEWEST level
    // chosen (not the level it was called with), so quick clicks can never leave an
    // older choice stored: the last click always wins.
    var actSaveChain = Promise.resolve();
    function actSaveHelpPref(h) {
      if (!actState.userId) return Promise.resolve();
      actSaveChain = actSaveChain.then(async function () {
        var latest = actState.help || h;
        try { await actDb().from('cod_action_prefs').upsert({ user_id: actState.userId, help_level: latest, updated_at: new Date().toISOString() }, { onConflict: 'user_id' }); } catch (e) {}
      });
      return actSaveChain;
    }
    // AmitCoder.html's own top-level `const db` (its real, already-connected Supabase
    // client - see AmitCoder.html line 535) is reused here by plain name, same as
    // every classic <script> on that page already shares it. actDb() only falls back
    // to a harmless no-op if, for some reason, this ever runs outside that page.
    function actDb() {
      try { if (typeof db !== 'undefined' && db) return db; } catch (e) {}
      return { from: function () { return { select: function () { return { eq: function () { return { maybeSingle: function () { return Promise.resolve({ data: null }); } }; } }; }, upsert: function () { return Promise.resolve(); } }; }, auth: { getSession: function () { return Promise.resolve({ data: {} }); } } };
    }

    actAPI = {
      show: async function (cfg) {
        actState.cfg = cfg; actState.idx = 0; actState.help = 'little'; actState.showAttempt = 0; actState.lineAttempt = {};
        var a = q('action');
        a.innerHTML = actCardHtml(cfg);
        a.hidden = false;
        q('log').classList.add('split');
        aq('sqlBox').innerHTML = (cfg.code || '').replace(/&/g, '&amp;').replace(/</g, '&lt;') + '<button class="act-copybtn" id="act-copyBtn" onclick="window.AmitCoderScreen.actDoCopy()">Copy</button>';
        await actLoadHelpPref();
        if (!cfg.personName && actState.name) { var hey = aq('heyLine'); if (hey) hey.textContent = 'Hey ' + actState.name + ','; }
      },
      hide: function () {
        clearTimeout(actState.closeT);
        var a = q('action'); a.hidden = true; a.innerHTML = '';
        q('log').classList.remove('split');
      },
      /* The person pressed Close: tell Amit where they stopped, so Amit comes back and asks what went wrong instead of silently carrying on. */
      cancel: function () {
        var c = actState.cfg, where = '';
        if (c && !aq('thanksCard').classList.contains('show')) {
          var walking = aq('walk').classList.contains('show'), s = c.steps && c.steps[actState.idx];
          var plain = function (t) { return String(t || '').replace(/&(amp|lt|gt|quot);/g, function (m, k) { return { amp: '&', lt: '<', gt: '>', quot: "'" }[k]; }); };
          where = walking && s ? 'I was on step ' + (actState.idx + 1) + ' of ' + c.steps.length + ' (' + plain(s.label) + ')' : 'I had only seen the first card and had not started the steps';
          where += ' of "' + plain(c.walkTitle || 'the steps') + '"' + (c.ask ? ', which asked: ' + plain(c.ask) : '');
        }
        actAPI.hide();
        var box = q('box');
        if (where && box && !box.value.trim()) { box.value = 'I closed the steps panel you put on the right without finishing. ' + where + '. Please do not carry on as if it was done. Ask me what happened: was something wrong, was I unsure about it (for example a permission or approval you asked for), or is there another way you can help?'; send(); }
      },
      toggleWhy: function () { aq('whyBox').classList.toggle('open'); },
      doCopy: function () {
        var sql = (actState.cfg && actState.cfg.code) || '';
        if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(sql).catch(function () {});
        var b = aq('copyBtn'); b.textContent = 'Copied'; b.classList.add('done');
        setTimeout(function () { b.textContent = 'Copy'; b.classList.remove('done'); }, 1800);
      },
      startWalk: async function () {
        aq('mainCard').style.display = 'none';
        aq('walk').classList.add('show');
        await actLoadHelpPref();
        actAPI.setHelp(actState.help, true);
      },
      setHelp: function (h, silent) {
        actState.help = h;
        ['Little', 'Some', 'Lot'].forEach(function (k) { aq('help' + k).classList.remove('act-active'); });
        aq('help' + (h === 'lot' ? 'Lot' : h === 'some' ? 'Some' : 'Little')).classList.add('act-active');
        if (!silent) {
          actSaveHelpPref(h);
          var n = aq('savedNote'); n.textContent = 'Saved as ' + ((actState.cfg && actState.cfg.personName) || 'your') + '’s preference — opens at this level next time.';
          setTimeout(function () { n.textContent = ''; }, 2400);
        }
        actRenderStep();
      },
      toggleFurther: function () { aq('furtherBox').classList.toggle('open'); },
      toggleRemind: function (i) { aq('remindbox' + i).classList.toggle('open'); },
      toggleCheck: function (i) {
        var dot = aq('cdot' + i), li = aq('cli' + i), now = dot.classList.toggle('act-done');
        li.classList.toggle('act-done', now); dot.textContent = now ? '✓' : '';
      },
      showMe: function () {
        aq('showmeNote').classList.add('show'); actState.showAttempt++;
        setTimeout(function () { var ins = aq('genInsert'); ins.innerHTML = actCorrection(actState.showAttempt); ins.classList.add('show'); }, 1400);
      },
      showMeLine: function (i) {
        aq('cshow' + i).classList.add('show'); actState.lineAttempt[i] = (actState.lineAttempt[i] || 0) + 1;
        setTimeout(function () { var ins = aq('insert' + i); ins.innerHTML = actCorrection(actState.lineAttempt[i]); ins.classList.add('show'); }, 1400);
      },
      nextStep: function () {
        var steps = actState.cfg.steps;
        if (actState.idx < steps.length - 1) { actState.idx++; actRenderStep(); return; }
        /* Honest finish: nothing is "verified" here. The person's yes goes to Amit in the chat, and Amit checks it. */
        var v = aq('verifyMsg'); v.textContent = 'Telling Amit you\'re done…';
        var box = q('box');
        if (box && !box.value.trim()) { box.value = 'I have done the steps you put on the right. Please check that it worked, then carry on.'; send(); }
        setTimeout(function () { v.textContent = ''; aq('walk').classList.remove('show'); aq('thanksCard').classList.add('show'); actState.closeT = setTimeout(actAPI.hide, 2500); }, 900);   /* thanks shows a moment, then the panel closes by itself */
      }
    };
    /* ── ENGINE → PANEL (2026-12-07): when the person must act in another program, Claude ends its reply with one fenced block
       ```amit-action {json} ```  (the instruction is in amit_coder_engine.js, ACTION_TEXT). Here the page spots it, hides it from the
       chat, cleans it (every word is escaped, a link must be https) and opens the panel. The same block is never shown twice. ── */
    var ACT_OPEN = '```amit-action';
    function actEsc(v) { return String(v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
    function actVisible(full) { var i = full.indexOf(ACT_OPEN); return i < 0 ? full : full.slice(0, i).replace(/\s+$/, ''); }
    function actNormalize(o) {
      var s = function (v, n) { return actEsc(String(v == null ? '' : v).slice(0, n || 600)); };
      var steps = (Array.isArray(o.steps) ? o.steps : []).slice(0, 12).map(function (st) {
        st = st || {};
        var first = st.some || st.little || st.label || '';
        var lot = (Array.isArray(st.lot) && st.lot.length ? st.lot : [first]).slice(0, 10).map(function (x) { return { text: s(typeof x === 'string' ? x : (x && x.text), 500) }; });
        var out = { label: s(st.label || 'Step', 140), little: s(st.little || first, 600), some: s(st.some || st.little || st.label, 900), further: s(st.further, 900), lot: lot };
        if (st.link && /^https:\/\//i.test(String(st.link.url || ''))) out.link = { url: actEsc(String(st.link.url).slice(0, 500)), text: s(st.link.text || 'Open the page', 80) };
        if (!out.link) { out.little = out.little.replace(/\{\{link\}\}/g, 'the page'); out.some = out.some.replace(/\{\{link\}\}/g, 'the page'); out.lot.forEach(function (l) { l.text = l.text.replace(/\{\{link\}\}/g, 'the page'); }); }
        return out;
      });
      if (!steps.length) throw new Error('no steps');
      return { personName: '', why: s(o.why, 900), ask: s(o.ask, 500), code: String(o.code || '').slice(0, 20000), walkTitle: s(o.title, 100), thanksLine: s(o.thanks, 200), steps: steps };
    }
    function actTake(full) {
      var m = /```amit-action\s*([\s\S]*?)```/.exec(full);
      if (!m) return full;
      if (m[1] !== actState.lastRaw) {
        actState.lastRaw = m[1];
        try { actAPI.show(actNormalize(JSON.parse(m[1]))); }
        catch (e) { row('err', 'Amit tried to put the steps on the right of the screen, but they could not be read. Say so in the chat and Amit will walk you through it in words.', 0, true); }
      }
      return (full.slice(0, m.index) + full.slice(m.index + m[0].length)).trim();
    }
    function follow() { var l = q('logmsgs'); if (l.scrollHeight - l.scrollTop - l.clientHeight < 140) l.scrollTop = l.scrollHeight; }
    function fold(title, body, t, open) { var w = row('', null, t), d = document.createElement('details'), s = document.createElement('summary'), p = document.createElement('pre'); s.textContent = title; p.textContent = body; d.open = !!open; d.append(s, p); w.appendChild(d); return { s: s, p: p, d: d }; }

    /* attachments waiting to go with the next message. Nothing is sent until the person presses send. */
    var pics = [], MAX_FILES = 4, MAX_PIC = 900000, MAX_ALL = 3500000, HELPER = 'http://localhost:8710', TAG = 'amit-coder', capTimer = null, capTaken = {};
    function picNote(t) { row('err', t, 0, true); q('logmsgs').scrollTop = q('logmsgs').scrollHeight; }
    function thumb(p) {
      var el = document.createElement(p.url ? 'img' : 'span');
      if (p.url) { el.src = p.url; el.alt = p.name; el.title = p.name; } else { el.className = 'doc'; el.textContent = '\ud83d\udcc4 ' + p.name; }
      return el;
    }
    function picPaint() {
      var box = q('pics'); box.textContent = ''; box.hidden = !pics.length;
      pics.forEach(function (p) {
        var d = document.createElement('div'), x = document.createElement('button'); d.className = 'pic';
        x.textContent = '\u00d7'; x.title = 'Remove ' + p.name; x.onclick = function () { pics.splice(pics.indexOf(p), 1); picPaint(); };
        d.append(thumb(p), x); box.appendChild(d);
      });
    }
    function attach(item) {
      var total = pics.reduce(function (n, p) { return n + p.data.length; }, item.data.length);
      if (pics.length >= MAX_FILES) { picNote('A message can hold ' + MAX_FILES + ' attachments. Remove one first.'); return false; }
      if (total > MAX_ALL) { picNote(item.name + ' makes this message too large. Send it in a message of its own, or ask Amit to open it from your computer.'); return false; }
      pics.push(item); picPaint(); return true;
    }
    async function addPicture(blob, name) {
      try {
        var bmp = await createImageBitmap(blob), scale = Math.min(1, 1600 / Math.max(bmp.width, bmp.height)), url = '';
        for (var n = 0; n < 6; n++, scale *= 0.8) {
          var c = document.createElement('canvas'); c.width = Math.max(1, Math.round(bmp.width * scale)); c.height = Math.max(1, Math.round(bmp.height * scale));
          var g = c.getContext('2d'); g.fillStyle = '#fff'; g.fillRect(0, 0, c.width, c.height); g.drawImage(bmp, 0, 0, c.width, c.height);
          url = c.toDataURL('image/png'); if (url.length > MAX_PIC) url = c.toDataURL('image/jpeg', 0.85);
          if (url.length <= MAX_PIC) break;
        }
        if (url.length > MAX_PIC) { picNote('That picture is too large to send.'); return false; }
        return attach({ name: name || 'picture', url: url, media_type: url.slice(5, url.indexOf(';')), data: url.slice(url.indexOf(',') + 1) });
      } catch (e) { picNote('That file could not be read as a picture.'); return false; }
    }
    async function addFile(f) {
      var name = f.name || 'file';
      if (/^image\//.test(f.type)) return addPicture(f, name);
      if (f.type === 'application/pdf' || /\.pdf$/i.test(name)) {
        if (f.size > 2500000) { picNote(name + ' is too large to attach. Ask Amit to open it from your computer instead.'); return false; }
        var url = await new Promise(function (res) { var r = new FileReader(); r.onload = function () { res(String(r.result)); }; r.onerror = function () { res(''); }; r.readAsDataURL(f); });
        return url ? attach({ name: name, media_type: 'application/pdf', data: url.slice(url.indexOf(',') + 1) }) : false;
      }
      if (f.size > 300000) { picNote(name + ' is too large to attach. Ask Amit to open it from your computer instead.'); return false; }
      var text = await f.text();
      if (text.indexOf('\u0000') >= 0 || text.indexOf('\ufffd') >= 0) { picNote(name + ' is a kind of file that cannot be attached yet. Pictures, PDFs and text or code files work.'); return false; }
      return attach({ name: name, media_type: 'text/plain', data: text });
    }
    function picFiles(list) { Array.prototype.slice.call(list || []).reduce(function (p, f) { return p.then(function () { return addFile(f); }); }, Promise.resolve()); }
    async function helperJson(path) { try { var r = await fetch(HELPER + path, { cache: 'no-store' }); return await r.json(); } catch (e) { return null; } }
    async function capture() {
      var from = Date.now() - 2000, until = Date.now() + 10 * 60000;
      var j = await helperJson('/api/menu/open?id=show-amit&origin=' + TAG);
      if (!j || !j.ok) { picNote('Show Amit did not open.' + (j && j.error ? ' ' + j.error : ' The Amit Helper did not answer.')); return; }
      clearInterval(capTimer); var looking = false;
      capTimer = setInterval(async function () {          // only a picture sent back to the Coder, made after this press, is taken
        if (Date.now() > until) { clearInterval(capTimer); return; }
        if (looking) return; looking = true;
        try {
          var s = await helperJson('/api/showamit/pending');
          if (s && s.id && s.origin === TAG && Number(s.id) >= from && !capTaken[s.id]) {
            var r = await fetch(HELPER + '/api/showamit/pending.png?id=' + encodeURIComponent(s.id), { cache: 'no-store' });
            if (r.ok) {
              capTaken[s.id] = true;
              if (await addPicture(await r.blob(), s.name || 'screen capture')) {
                var asked = /^Question: ([^|]*)/.exec(s.text || ''), b = q('box');
                if (asked) b.value = (b.value && !/\s$/.test(b.value) ? b.value + ' ' : b.value) + asked[1].trim();
                b.focus();
              }
            }
          }
        } catch (e) {} finally { looking = false; }
      }, 1000);
    }
    function picRow(text, sent) { var w = row('you', text, 0, true); sent.forEach(function (p) { w.appendChild(thumb(p)); }); return w; }
    function withPics(o, sent) { return sent.length ? Object.assign({ files: sent.map(function (p) { return { name: p.name, media_type: p.media_type, data: p.data }; }) }, o) : o; }
    function picsRefused(sent) { picNote('This Amit Helper is older and cannot take attachments yet. Your words were sent without them.'); pics = sent.concat(pics); picPaint(); }

    /* the Workshop buttons now live on the Helper bar; a press arrives as an engine event and is sent as if the page's own button had been pressed */
    var BAR = { save: 'Save and wrap up', scripture: 'Study Scripture', apps: 'What apps are there?', release: 'Helper release rules (loads the rules only)' };
    function barBtn(key) { return { dataset: { b: key, label: BAR[key] }, classList: { add: function () {} } }; }
    function pressed(key) {
      if (key === 'sessions') { var o = q('past-open'); if (!o.disabled) o.click(); return; }
      if (key === 'resume') { var r = q('resume'); if (r.disabled) row('quiet', '“Resume last” cannot be used before the computer is connected.', 0, true); else r.click(); return; }
      if (!Object.prototype.hasOwnProperty.call(BAR, key)) return;
      if (run && !run.over) { row('quiet', '“' + BAR[key] + '” was pressed on the bar while Amit was working. Press it again when the job is finished.', 0, true); return; }
      send(barBtn(key));
    }
    function send(button) {
      var typed = q('box').value.trim(), sent = button ? [] : pics.slice();
      if (!ready || (!typed && !button && !sent.length)) return;
      if (!button && typed && paneFill && paneFill(typed)) { q('box').value = ''; live = ''; return; }   // a question is open: these words are the answer, not a new message
      if (run && !run.over) {                       // Amit is working: this message joins the job
        if (button || (!typed && !sent.length)) return;
        q('box').value = ''; live = ''; extra++; if (sent.length) { pics = []; picPaint(); }
        picRow(typed + '  (sent while Amit was working)', sent); q('logmsgs').scrollTop = q('logmsgs').scrollHeight;
        link().send(typed, withPics(opts(), sent)).then(function (ok) { if (ok === 'no-attachments') { picsRefused(sent); } else if (!ok) { extra--; row('err', 'That message could not be delivered.' + (link().lastError() ? ' ' + link().lastError() : ''), 0, true); if (!q('box').value) q('box').value = typed; pics = sent.concat(pics); picPaint(); } });
        return;
      }
      extra = 0;
      var label = button ? '[Button: ' + button.dataset.label + ']' : '', text = [label, typed].filter(Boolean).join('  ');
      hush();
      live = '';
      run = { p0: performance.now(), open: 0, text: text }; blocks = {}; burnStart();
      q('box').value = ''; if (sent.length) { pics = []; picPaint(); } picRow(text, sent); detailsButton(); controls(); watchStart();
      link().send(typed, withPics(Object.assign({ button: button ? button.dataset.b : '' }, opts()), sent)).then(function (ok) {
        if (ok === 'no-attachments') { picsRefused(sent); return; }
        if (ok) { if (button) button.classList.add('used'); return; }
        row('err', 'The message could not be delivered.' + (link().lastError() ? ' ' + link().lastError() : ''), 0, true);
        if (!q('box').value) q('box').value = typed;
        pics = sent.concat(pics); picPaint();
        end();
      });
    }
    function end() {
      if (!run || run.over) return;
      run.done = performance.now() - run.p0; run.over = true;
      if (run.btn) { run.btn.classList.add('finished'); run.label.textContent = 'Details \u00b7 ' + secs(run.done) + 's'; if (run.reply && run.reply.classList.contains('pending')) run.reply.textContent = 'No reply came back.'; if (shown && shown.t === run.label) q('details-title').textContent = run.label.textContent; }
      if (watch && watch.state !== 'stop') watchHide();
      controls();
    }
    var short = function (s, n) { s = String(s).replace(/\s+/g, ' '); return s.length > n ? s.slice(0, n) + '…' : s; };
    var argOf = function (i) { return (i && (i.file_path || i.command || i.pattern || i.query || i.url || i.description || i.prompt)) || ''; };
    function resultText(c) { if (typeof c === 'string') return c; if (Array.isArray(c)) return c.map(function (x) { return x.type === 'text' ? x.text : '[' + x.type + ']'; }).join('\n'); return JSON.stringify(c, null, 2); }
    /* ── the status box: working, waiting for the person, quiet, or stopped. It never looks busy when nothing is happening ── */
    var QUIET_MS = 60000;
    function watchStart() { clearInterval(watch && watch.timer); watch = { state: 'work', count: 0, step: 'Starting…', worked: 0, last: Date.now(), tick: Date.now(), quietFrom: Date.now(), timer: setInterval(watchTick, 500) }; watchPaint(); }
    function watchHide() { if (watch) clearInterval(watch.timer); watch = null; q('status').hidden = true; }
    function watchStep(text) { if (!watch || watch.state === 'stop') return; if (text) watch.step = text; watch.last = watch.quietFrom = Date.now(); watchPaint(); }
    function watchTick() {
      if (!watch || watch.state === 'stop') return;
      var now = Date.now(); if (!(run && run.open)) watch.worked += now - watch.tick; else watch.quietFrom = now;
      watch.tick = now; watchPaint();
    }
    function watchAction(label, gold, fn) { var b = document.createElement('button'); b.textContent = label; if (gold) b.className = 'gold'; b.onclick = fn; q('status-acts').appendChild(b); }
    function watchPaint() {
      if (!watch) return;
      var idle = Date.now() - watch.last, kind = watch.state === 'stop' ? 'stop' : run && run.open ? 'you' : Date.now() - watch.quietFrom >= QUIET_MS ? 'slow' : 'work';
      if (kind === 'you' && paneId) { q('status').hidden = true; return; }   // the question is already asked in the split on the right: no second "Waiting for you" box
      var s = Math.floor(watch.worked / 1000), box = q('status');
      q('status-time').textContent = Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0');
      var title = kind === 'work' ? watch.step : kind === 'you' ? 'Waiting for you' : kind === 'slow' ? 'Nothing new for ' + Math.max(1, Math.floor(idle / 60000)) + ' minute(s)' : watch.title;
      var more = kind === 'work' ? 'Connected. ' + (watch.count ? watch.count + ' step(s) so far. ' : '') + 'Last activity ' + (idle < 2000 ? 'just now.' : Math.round(idle / 1000) + ' seconds ago.') : kind === 'you' ? 'Amit has paused until you answer the question above. The work clock is paused.' : kind === 'slow' ? 'Your computer is still connected and the job has not ended. Some steps take a while. You can wait or stop.' : watch.more;
      if (q('status-title').textContent !== title) q('status-title').textContent = title;
      q('status-more').textContent = more; box.hidden = false;
      if (box.dataset.kind === kind && !watch.redraw) return;
      box.dataset.kind = kind; watch.redraw = false; box.className = kind; q('status-acts').textContent = '';
      if (kind === 'you') watchAction('Show me the question', true, function () { var p = root.querySelector('#cd-log .permit button:not([disabled])'); if (p) p.closest('.permit').scrollIntoView({ block: 'center' }); });
      if (kind === 'slow') { watchAction('Keep waiting', false, function () { watch.quietFrom = Date.now(); watchPaint(); }); watchAction('Stop this job', true, function () { q('stop').click(); }); }
      if (kind === 'stop') {
        if (watch.session) watchAction('Check what was done and continue', true, function () { carryOn(watch && watch.session); });
        watchAction('Close this', false, watchHide);
      }
    }
    function watchStopped(title, more, session) { if (!watch) watchStart(); clearInterval(watch.timer); watch.state = 'stop'; watch.title = title; watch.more = more; watch.session = session || null; watch.redraw = true; watchPaint(); }
    function carryOn(id) {
      if (!id) return;
      if (!ready) { q('status-more').textContent = 'Still reconnecting to your computer. Press it again in a few seconds.'; return; }
      watchHide();
      link().open(id, opts()).then(function (ok) {
        if (!ok) { row('err', 'That conversation could not be reopened. ' + link().lastError(), 0, true); return; }
        setTimeout(function () { q('box').value = 'The job was cut off. First check what was already done, so nothing is done twice. Then continue where you left off.'; send(); }, 1800);
      });
    }
    function stepWords(c) {
      var i = c.input || {}, file = String(i.file_path || i.notebook_path || '').split(/[\\/]/).pop();
      if (c.name === 'Read') return 'Reading ' + (file || 'a file');
      if (/^(Edit|Write|MultiEdit|NotebookEdit)$/.test(c.name)) return 'Changing ' + (file || 'a file');
      if (/^(Bash|PowerShell)$/.test(c.name)) return String(i.description || 'Running a step').split('|')[0].trim() || 'Running a step';
      if (/^(Grep|Glob)$/.test(c.name)) return 'Searching ' + (String(i.path || '').split(/[\\/]/).pop() || 'your files') + (i.pattern ? ' for “' + short(i.pattern, 36) + '”' : '');
      if (/^Web/.test(c.name)) return 'Looking on the internet';
      return 'Working on a step';
    }

    /* ── microphone and speaker. Both stay as set until the person turns them off. The listening and the voice are the Helper's ── */
    var micOn = false, micSeq = -1, micLoop = 0, micNote = '', interim = '', spkOn = false, speaking = false, spkTimer = null, spkSeen = 0, cutting = false;
    var tellers = { 'not-allowed': 'The microphone is not allowed on this computer.', 'no-mic': 'No microphone was found.', network: 'The speech service could not be reached.' };
    function voiceLine() {
      var text = '';
      if (micOn) text = speaking ? 'Microphone on. Waiting while Amit reads…' : 'Microphone on. Enter or right-click sends.';
      else if (speaking) text = 'Reading aloud…';
      if (micNote) text = (text ? text + '  ·  ' : '') + micNote;
      q('voice-text').textContent = text; q('hush').hidden = !speaking; q('voice').hidden = !text;
      [['mic', micOn], ['spk', spkOn]].forEach(function (p) { q(p[0]).classList.toggle('on', p[1]); q(p[0]).setAttribute('aria-pressed', String(p[1])); q(p[0]).disabled = !ready && !p[1]; });
      q('box').classList.toggle('listening', micOn);
    }
    // words go to the message box wherever the person last clicked
    function putWords(w) {
      var b = q('box'), space = b.value && !/\s$/.test(b.value) ? ' ' : '';
      if (document.activeElement === b) b.setRangeText(space + w, b.selectionStart, b.selectionEnd, 'end'); else b.value += space + w;
      b.scrollTop = b.scrollHeight;
    }
    // the phrase still being spoken is in the box already, and is corrected in place until it is final
    var live = '', swallow = 0;   /* swallow: after Enter sent a phrase still being spoken, its late words are dropped until its final arrives (or 2.5 s) */
    function putLive(text, done) {
      var b = q('box'), v = b.value, at = live ? v.lastIndexOf(live) : -1;
      if (at < 0) { if (!text) { live = ''; return; } putWords(text); live = done ? '' : text; return; }
      var caret = b.selectionStart, atEnd = caret >= at + live.length, shift = text.length - live.length;
      b.value = v.slice(0, at) + text + v.slice(at + live.length);
      if (document.activeElement === b && atEnd) b.selectionStart = b.selectionEnd = Math.max(0, Math.min(b.value.length, caret + shift));
      b.scrollTop = b.scrollHeight; live = done ? '' : text;
    }
    function micDown(why) { cancelReconnect(); pollFails = 0; live = ''; micOn = false; micLoop++; interim = ''; micNote = why || ''; voiceLine(); }
    var again = null, pollFails = 0;
    function cancelReconnect() { if (again) { clearTimeout(again); again = null; } }   /* a pending automatic reconnect must not fire after the person acted by hand */
    function reconnect(after) {
      if (!micOn || again) return;
      live = ''; micNote = 'Reconnecting the microphone… words said right now may be missed.'; voiceLine();
      again = setTimeout(function () {
        again = null; if (!micOn) return;
        link().mic('on').then(function (ok) { if (!micOn) { if (ok) link().mic('off'); return; } if (ok) { micNote = ''; voiceLine(); } else reconnect(5000); });
      }, after);
    }
    function listenLoop(mine) {
      link().micWords(micSeq).then(function (j) {
        if (mine !== micLoop) return;
        if (!j) {   // one failed request is not the end: retry twice before stopping the microphone
          if (micOn && ++pollFails <= 2) { micNote = 'Reconnecting the microphone…'; voiceLine(); setTimeout(function () { if (mine === micLoop && micOn) listenLoop(mine); }, 800); return; }
          link().mic('off'); micDown('The microphone stopped: the connection to your computer did not answer.'); return;
        }
        pollFails = 0; micSeq = j.seq;
        if (j.gap) { var gapNote = 'Some words may have been missed while this page was not listening.'; micNote = gapNote; voiceLine(); setTimeout(function () { if (micNote === gapNote) { micNote = ''; voiceLine(); } }, 8000); }
        (j.events || []).forEach(function (ev) {
          if (swallow && (ev.k === 'final' || ev.k === 'interim')) { var skip = Date.now() <= swallow; if (ev.k === 'final' || !skip) swallow = 0; if (skip) return; }   // the late words of the phrase Enter already sent
          if (ev.k === 'final' && ev.t) putLive(ev.t, true);
          else if (ev.k === 'interim' && ev.t) putLive(ev.t, false);
          else if (ev.k === 'error' && /not-allowed|no-mic|unsupported/.test(ev.t)) { link().mic('off'); micDown(tellers[ev.t] || 'Amit cannot listen on this computer.'); }
          else if (ev.k === 'error' || ev.k === 'coderoff') reconnect(1500);
          if (ev.k === 'final' || ev.k === 'interim') { if (micNote.indexOf('Reconnecting') === 0) micNote = ''; }
        });
        if (mine !== micLoop) return;
        voiceLine(); listenLoop(mine);
      });
    }
    function micStart() {
      cancelReconnect(); pollFails = 0;
      q('box').focus();   // the cursor goes into the message box first, before anything is switched on
      hush(); micNote = 'Turning the microphone on…'; voiceLine(); q('mic').disabled = true;
      link().micWords(-1).then(function (j) {
        micSeq = j ? j.seq : -1;
        if (cancelStart) return false;
        return j ? link().mic('on') : false;
      }).then(function (ok) {
        q('mic').disabled = false;
        comingBack = false;
        if (cancelStart) {   // a question arrived while it was turning on: it stays off, and is still owed back
          cancelStart = false;
          if (ok) link().mic('off');
          micNote = 'The microphone is paused while a question waits. It comes back after your last answer.'; voiceLine(); return;
        }
        if (!ok) { micDown(link().lastError() || 'The microphone needs Amit Helper 2.38 or newer.'); return; }
        micOn = true; live = ''; micNote = ''; q('box').focus(); voiceLine(); listenLoop(++micLoop);
      });
    }
    function micStop() {
      cancelReconnect();
      micOn = false; interim = ''; voiceLine();
      var mine = micLoop;   // the last words still arrive just after switching off
      link().mic('off').then(function () { setTimeout(function () { if (mine === micLoop) micLoop++; }, 1500); });
    }
    // Enter or right-click while the microphone is on: collect the last words, send, and keep listening
    function voiceSend() {
      if (cutting) return;
      if (q('box').value.trim()) {   // words in the box (typed, or spoken and shown, even if the last phrase is not final yet): send AT ONCE
        var hadLive = !!live; micNote = ''; if (hadLive) swallow = Date.now() + 6000;   // 6 s at most; it ends 0.7 s after the Helper says the phrase is finished
        send(); live = ''; interim = ''; voiceLine(); q('box').focus();
        if (hadLive) { try { var cp = link().mic('cut'); if (cp && cp.then) cp.then(function () { if (swallow) swallow = Math.min(swallow, Date.now() + 700); }); } catch (e) {} }   // the Helper finishes that phrase in the background; its words are dropped above
        return;
      }
      cutting = true;
      var done = false, t0 = Date.now();
      function finish() {
        if (done) return; done = true;
        setTimeout(function () {
          cutting = false; interim = '';
          var had = q('box').value.trim(), waited = Date.now() - t0;
          micNote = had ? '' : 'Nothing was heard, so nothing was sent.';
          if (had && waited > 1000) {   // v0.59: say how long it took, so a slow Enter can be measured
            var note = 'Sent ' + (waited / 1000).toFixed(1) + ' s after Enter: it waited for your last words.'; micNote = note;
            setTimeout(function () { if (micNote === note) { micNote = ''; voiceLine(); } }, 8000);
          }
          send(); voiceLine(); if (micOn) q('box').focus();
        }, 400);
      }
      var p = null; try { p = link().mic('cut'); } catch (e) { p = null; }
      if (p && p.then) p.then(finish, finish);
      setTimeout(finish, 3000);   // if the Helper does not answer, send anyway: Enter must never stay dead
    }
    // what is read aloud: the words, without the marks, code blocks or long file paths
    function forEars(text) {
      var BS = String.fromCharCode(92), tick = String.fromCharCode(96);
      return String(text || '')
        .replace(new RegExp(tick + tick + tick + '[^]*?' + tick + tick + tick, 'g'), ' There is code on the screen. ')
        .replace(/^\s*\|?[\s:\-|]+\|[\s:\-|]*$/gm, '')
        .replace(/^\s*\|(.*)\|\s*$/gm, function (m, row) { return row.split('|').map(function (c) { return c.trim(); }).filter(Boolean).join(', ') + '.'; })
        .replace(/\[([^\]]+)\]\([^)]*\)/g, '$1')
        .replace(new RegExp('[A-Za-z]:' + BS + BS + '[^' + tick + '"\\n]*' + BS + BS + '([^' + BS + BS + tick + '"\\s]+)', 'g'), '$1')
        .replace(new RegExp('[*#>' + tick + ']', 'g'), '')
        .replace(/\n{2,}/g, '\n').trim();
    }
    function watchSpeaking() {
      clearTimeout(spkTimer);
      spkTimer = setTimeout(function () {
        link().sayState().then(function (j) {
          if (!speaking) return;
          if (j && j.speaking) { spkSeen = Date.now(); watchSpeaking(); return; }
          if (Date.now() - spkSeen < 1500) { watchSpeaking(); return; }
          speaking = false; voiceLine();
        });
      }, 800);
    }
    function readAloud(text) {
      if (!spkOn || !active) return;   /* only the open bench speaks */
      var words = forEars(text); if (!words) return;
      speaking = true; spkSeen = Date.now(); voiceLine();
      link().say(words).then(function (ok) { if (!ok) { speaking = false; micNote = 'That could not be read aloud.'; voiceLine(); } else watchSpeaking(); });
    }
    function hush() { if (!speaking) return; speaking = false; clearTimeout(spkTimer); link().sayStop(); voiceLine(); }
    q('mic').onclick = function () { heldForQuestion = false; comingBack = false; cancelStart = false; if (micOn) micStop(); else micStart(); };   // the person's own press wins
    q('spk').onclick = function () { spkOn = !spkOn; if (!spkOn) hush(); voiceLine(); };
    q('hush').onclick = hush;
    var showing = function () { return root.offsetParent !== null; };
    var onDocKey = function (e) {
      if (!micOn || !showing() || e.key !== 'Enter' || e.shiftKey || e.isComposing) return;   // an Enter that finishes an IME composition is not a send
      var el = e.target; if (el !== q('box') && /^(INPUT|SELECT|TEXTAREA)$/.test(el.tagName)) return;   // other boxes keep their own Enter
      e.preventDefault(); e.stopPropagation(); if (!e.repeat) voiceSend();   // a held Enter sends once, not on every repeat
    };
    document.addEventListener('keydown', onDocKey, true);
    root.addEventListener('contextmenu', function (e) { if (micOn) { e.preventDefault(); voiceSend(); } });
    var onPageHide = function () { if (micOn || speaking) link().leaving(micOn, speaking); };
    window.addEventListener('pagehide', onPageHide);

    /* ── approval cards. The Helper's engine writes the card and decides what needs one; this only shows it ── */
    function make(tag, cls, text) { var e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; }
    function askCard(c, yesText, onceText, onAnswer) {
      var d = make('div', 'permit'); d.appendChild(make('h3', '', c.title));
      [['Why: ', c.why], ['What it does: ', c.what]].forEach(function (p) { if (!p[1]) return; var line = make('p'); line.appendChild(make('span', 'k', p[0])); line.appendChild(document.createTextNode(p[1])); d.appendChild(line); });
      (c.warnings || []).forEach(function (w) { d.appendChild(make('div', 'warn', '⚠ ' + w)); });
      if (c.heads) d.appendChild(make('div', 'heads', 'ℹ ' + c.heads));
      var bar = make('div'), yes = make('button', 'gold', yesText), no = make('button', '', 'No'); bar.append(yes, no);
      if (c.details) {
        var more = make('button', 'more', 'Show details'), pre = make('pre', '', c.details); pre.hidden = true;
        more.onclick = function () { pre.hidden = !pre.hidden; more.textContent = pre.hidden ? 'Show details' : 'Hide details'; };
        bar.appendChild(more); d.append(bar, pre);
      } else d.appendChild(bar);
      d.appendChild(make('div', 'once', onceText));
      var answer = function (ok) {
        yes.disabled = no.disabled = true;
        onAnswer(ok).then(function (result) { yes.remove(); no.remove(); bar.appendChild(make('b', '', result.text)); if (result.then) result.then(); });
      };
      yes.onclick = function () { answer(true); }; no.onclick = function () { answer(false); };
      return d;
    }
    // waiting in the Amit Question window: one quiet line here, with a way to answer without the window
    var waits = {};
    // THE MICROPHONE HANDOVER: off while any question is waiting; back on after the last one, only if it was on before.
    // It comes back when the reply is finished; while Amit is still working, after a quiet wait long enough for a follow-up question.
    // Turning on takes a moment, so a question that arrives during that moment cancels it (comingBack / cancelStart).
    var heldForQuestion = false, backTimer = null, BACK_AFTER_MS = 8000, comingBack = false, cancelStart = false;
    function holdMic() {
      clearTimeout(backTimer);
      if (comingBack) { comingBack = false; cancelStart = true; heldForQuestion = true; }
      else {
        if (!micOn) return;
        heldForQuestion = true; micStop();
      }
      micNote = 'The microphone is paused while a question waits. It comes back after your last answer.'; voiceLine();
    }
    function replyFinished() { if (heldForQuestion) giveMicBack(300); }
    function giveMicBack(after) {
      clearTimeout(backTimer);
      backTimer = setTimeout(function () {
        if (!heldForQuestion || Object.keys(waits).length) return;
        heldForQuestion = false; micNote = '';
        q('box').focus();
        if (!micOn) { comingBack = true; micStart(); }
      }, after || BACK_AFTER_MS);
    }
    function waitDone(id, words) {
      paneClose(id);
      var x = waits[id]; if (!x) return null; delete waits[id];
      if (run && run.open) run.open--;
      if (words) { x.said.textContent = words; x.btn.remove(); } else x.w.remove();
      if (watch) { watch.last = watch.quietFrom = watch.tick = Date.now(); watchPaint(); }
      if (!Object.keys(waits).length) giveMicBack();
      return x;
    }
    function waitLine(id, kind, t, o) {
      if (waits[id]) return;
      var w = row('', null, t, true), d = make('div', 'permit');
      var said = make('p', '', kind === 'question' ? 'Amit is asking you something in the Amit Question window.' : 'Amit needs your yes. Answer in the Amit Question window.');
      var btn = make('button', '', kind === 'question' ? 'Skip it, I\u2019ll type instead' : 'Answer here instead');
      said.style.whiteSpace = 'pre-line'; d.append(said, btn); w.appendChild(d);
      waits[id] = { w: w, said: said, btn: btn, o: o, t: t };
      if (run) run.open++;
      watchPaint();
      holdMic();
      btn.onclick = function () {
        if (kind === 'question') { btn.disabled = true; link().permission(id, false).then(function () { waitDone(id, 'Type your answer below.'); }); return; }
        waitDone(id); permission(o, t, true);
      };
    }
    /* v0.25: a question is asked INSIDE this page's own split (the right half), not in a separate window. The window is only the fallback when this page is not open. */
    var paneId = '', paneFill = null;   /* paneFill(text): put typed words into the first unanswered question of the open panel; true when it took them */
    function paneClose(id) { if (!paneId || (id && id !== paneId)) return; paneId = ''; paneFill = null; var a = q('action'); a.hidden = true; a.textContent = ''; q('log').classList.remove('split'); }
    function paneAsk(id, items) {
      var a = q('action'), box = make('div', 'qp'), got = [], go = make('button', 'qp-go', 'Send my answer'), others = [];
      box.appendChild(make('h3', '', 'Amit is asking you'));
      function refresh() { go.disabled = !items.every(function (_, i) { return String(got[i] || '').trim(); }); }
      items.forEach(function (it, i) {
        box.appendChild(make('p', 'qp-q', it.text));
        var btns = [], other = make('textarea', 'qp-other'); other.placeholder = 'Or type your own answer here'; others[i] = other;
        (it.options || []).forEach(function (label, j) {
          var b = make('button', 'qp-opt', label); b.type = 'button';
          var note = (it.notes || [])[j]; if (note) b.appendChild(make('small', '', note));
          b.onclick = function () { btns.forEach(function (x) { x.classList.remove('on'); }); b.classList.add('on'); got[i] = label; other.value = ''; refresh(); };
          btns.push(b); box.appendChild(b);
        });
        other.oninput = function () { btns.forEach(function (x) { x.classList.remove('on'); }); got[i] = other.value; refresh(); };
        box.appendChild(other);
      });
      go.type = 'button'; go.disabled = true;
      go.onclick = function () { go.disabled = true; link().answer(id, got.map(function (x) { return String(x || '').trim(); })).then(function (ok) { if (!ok) { go.disabled = false; micNote = 'That answer could not be delivered. Press Send again.'; voiceLine(); } }); };
      box.appendChild(go);
      paneFill = function (text) {   // the first question with no answer yet takes the words; when all have one, send
        for (var k = 0; k < items.length; k++) {
          if (String(got[k] || '').trim()) continue;
          others[k].value = text; if (others[k].oninput) others[k].oninput();
          if (!go.disabled) go.click();
          return true;
        }
        return false;
      };
      /* v0.31: Enter sends the answer (Shift+Enter is a new line) and a right-click sends it too, the same as Send my answer. Nothing is sent until every question has an answer. */
      box.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); if (!go.disabled) go.click(); } });
      box.addEventListener('contextmenu', function (e) { e.preventDefault(); if (!go.disabled) go.click(); });
      a.textContent = ''; a.appendChild(box); a.hidden = false; a.scrollTop = 0; paneId = id; q('log').classList.add('split');
    }
    function popupNews(d, t) {
      if (!d || !d.request_id) return;
      var id = d.request_id;
      if (d.state === 'ask') { waitLine(id, 'question', t); if (waits[id]) waits[id].said.textContent = 'Amit is asking you something. Answer in the panel on the right, or skip it and type instead.'; paneAsk(id, d.items || []); return; }
      if (d.state === 'waiting') { if (d.kind === 'question') waitLine(id, 'question', t); return; }
      if (d.state === 'answered') { paneClose(id); waitDone(id, d.text || 'Answered.'); q('box').focus(); return; }
      if (d.kind === 'question') { if (!waits[id]) waitLine(id, 'question', t); waitDone(id, d.state === 'closed' ? 'The question window was closed without an answer.' : 'The question window could not be opened.'); return; }
      var x = waitDone(id); if (x && x.o) permission(x.o, x.t, true);   // closed or could not open: the card appears here
    }
    function permission(o, t, here) {
      if (o.popup && !here) { waitLine(o.request_id, 'request', t, o); return; }
      var req = o.request, w = row('', null, t, true);
      // An older Helper sends no card: then the technical request is shown as it is.
      var card = o.card || { title: 'Claude Code asks permission to use ' + req.tool_name, what: 'This Helper can’t explain this request in everyday words.', warnings: [], details: JSON.stringify(req.input, null, 2) };
      if (run) run.open++;
      watchPaint();
      readAloud('I need your approval. ' + card.title + ' ' + (card.what || '') + ' ' + (card.why ? 'Why: ' + card.why + '. ' : '') + (card.warnings || []).join(' ') + ' Please click yes or no.');
      w.appendChild(askCard(card, 'Yes, do it', 'Your yes covers only this one action. If Amit needs to do something else, it is checked again.', function (ok) {
        hush();
        return link().permission(o.request_id, ok).then(function (sent) {
          if (run && run.open) run.open--;
          if (watch) { watch.last = watch.quietFrom = watch.tick = Date.now(); watchPaint(); }
          return { text: !sent ? 'This request is no longer waiting.' : ok ? 'You said yes.' : 'You said no.', then: function () { if (sent && run && run.panel) run.panel.appendChild(w.parentNode); } };
        });
      }));
      follow();
    }

    /* ── how often to be asked. The level is kept and enforced on the person's computer ── */
    var NAMES = ['Ask me everything', 'Ask me some things', 'Ask me very little'], IDS = ['every', 'some', 'little'], level = -1, loosening = null;
    var ALWAYS_ASKS = ' Always asks: deleting, publishing, installing, spending money, sending information, closing or starting programs, anything Amit can’t explain, and loosening this setting. The check can miss things.';
    var ABOUT = ['Without asking: reading and searching your files. Asks first: every command and file change.',
      'Without asking: reading, searching and changing files inside this project. Asks first: commands, and anything outside this project.',
      'Without asking: everyday work, including commands and files outside this project.'];
    var levelButtons = function () { return Array.prototype.slice.call(q('levels').querySelectorAll('button')); };
    function drawLevel() {
      levelButtons().forEach(function (b, i) { b.classList.toggle('on', i === level); b.disabled = !ready || level < 0 || !!loosening; b.textContent = (i === level ? '✓ ' : '') + NAMES[i]; });
      if (level >= 0) q('level-text').textContent = ABOUT[level] + ALWAYS_ASKS;
    }
    function setLevel(i, yes) { return link().level(IDS[i], yes); }
    function chooseLevel(i) {
      if (i === level || loosening) return;
      if (i < level) { setLevel(i, false).then(function (ok) { row('quiet', ok ? 'Now set to “' + NAMES[i] + '”.' : 'The setting could not be changed.', 0, true); }); return; }
      var w = row('', null, 0, true);
      loosening = w;
      w.appendChild(askCard({ title: 'Let Amit ask you less often?', why: 'you chose “' + NAMES[i] + '”.', what: 'Amit will do more without checking with you first. You can switch back at any time.', warnings: ['Amit’s check for risky actions can miss some. For example, a script can delete files without saying so.'] },
        'Yes, change it', 'Only you can make this change. Asking more often happens right away.', function (ok) {
          var done = function (text) { loosening = null; drawLevel(); return { text: text }; };
          if (!ok) return Promise.resolve(done('Left at “' + NAMES[level] + '”.'));
          return setLevel(i, true).then(function (sent) { return done(sent ? 'Changed to “' + NAMES[i] + '”.' : 'The setting could not be changed.'); });
        }));
      drawLevel(); follow();
    }
    levelButtons().forEach(function (b, i) { b.onclick = function () { chooseLevel(i); }; });
    function askLevel() {
      link().level().then(function (ok) { if (!ok) q('level-text').textContent = 'Permission levels need Amit Helper 2.37 or newer.'; });
      link().understand();
    }

    /* ── how much detail to explain things with ── */
    var UNAMES = ['Plain words', 'Some experience', 'Technical / coder'], UIDS = ['plain', 'some', 'technical'], understand = -1;
    var understandButtons = function () { return Array.prototype.slice.call(q('understand').querySelectorAll('button')); };
    function drawUnderstand() {
      understandButtons().forEach(function (b, i) { b.classList.toggle('on', i === understand); b.disabled = !ready || understand < 0; b.textContent = (i === understand ? '✓ ' : '') + UNAMES[i]; });
    }
    function chooseUnderstand(i) { if (i === understand || !ready) return; link().understand(UIDS[i]).then(function () {}); }
    understandButtons().forEach(function (b, i) { b.onclick = function () { chooseUnderstand(i); }; });

    /* ── plan use, as Claude Code reports it with its replies; shown as received ── */
    var kept = store('amit_coder_meter') || {}, meter = kept.meter || {}, meterAt = kept.at || 0;
    function drawMeter() {
      ['five_hour', 'seven_day'].forEach(function (key) {
        var w = meter[key]; if (!w) return;
        var el = q('m-' + key), pct = Math.round(w.utilization * 100), reset = w.resetsAt * 1000, past = reset < Date.now(), bar = el.querySelector('i');
        bar.style.width = past ? '0' : Math.min(100, pct) + '%'; bar.style.background = pct >= 90 ? '#ff6b5a' : pct >= 70 ? '#e8be46' : '#50d78c';
        el.querySelector('span').textContent = past ? 'has reset, waiting for a new reading' : pct + '% used';
        var d = new Date(reset), mins = Math.max(0, Math.round((reset - Date.now()) / 60000)), clock = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' });
        el.querySelector('small').textContent = past ? '' : mins < 1440 ? 'resets ' + clock + ' (in ' + Math.floor(mins / 60) + 'h ' + (mins % 60) + 'm)' : 'resets ' + d.toLocaleDateString([], { weekday: 'short' }) + ' ' + clock;
      });
      if (meterAt) { var a = Math.floor((Date.now() - meterAt) / 60000); q('age').textContent = a < 1 ? 'read just now' : 'read ' + a + ' min ago'; }
      gaugeFeed();
    }
    repeat(drawMeter, 15000);
    /* the gauge in the page's side bar shows what the meter row used to show (Ryan, 2026-12-06) */
    var curModel = '', curMode = '';
    /* ── BENCH HEAT (2026-12-07). The old ring showed history size against the 1,000,000-token window. That is not what drains the allowance: every request
       re-reads the whole history, and one message makes dozens of requests. Measured on the real sessions of Dec 6 and 7: at 33% of the window a session had
       already spent 3 to 4 million units, and the next hour cost about 8 million. So heat is on a much tighter scale, and it also reads the real 5-hour meter:
         history heat = (history now - the size of a fresh session) / 200k   -> 0% fresh, 100% at about 300k
         pace heat    = how fast the REAL 5-hour reading is rising; 100% when it will run out within 30 minutes and before it resets, 0% beyond 3 hours
       The ring shows the higher of the two. Pace uses only live readings from this page, never saved ones, so another login cannot fool it. ── */
    /* HEAT-BEGIN */
    var HEAT_RANGE = 200000, paceSamples = [];
    function heatBase(fresh) { return Math.min(150000, Math.max(60000, fresh || 105000)); }
    function heatFromHistory(ctx, fresh) { return Math.max(0, Math.min(100, Math.round((ctx - heatBase(fresh)) / HEAT_RANGE * 100))); }
    function paceAdd(w, now) {   /* w = the five_hour window of a rate-limit reading: {utilization 0..1, resetsAt seconds} */
      if (!w || typeof w.utilization !== 'number' || !w.resetsAt) return;
      if (paceSamples.length && paceSamples[paceSamples.length - 1].r !== w.resetsAt) paceSamples = [];
      paceSamples.push({ t: now, u: w.utilization, r: w.resetsAt });
      paceSamples = paceSamples.filter(function (s) { return now - s.t <= 45 * 60000; });
    }
    function paceNow(now) {      /* null = not enough readings yet; else {perHour (fraction), tteMin (null = not rising), toResetMin} */
      var n = paceSamples.length; if (n < 2) return null;
      var a = paceSamples[0], b = paceSamples[n - 1], spanMin = (b.t - a.t) / 60000;
      if (spanMin < 3) return null;
      var rate = (b.u - a.u) / (spanMin / 60), toReset = Math.max(0, (b.r * 1000 - now) / 60000);
      if (rate <= 0.0005) return { perHour: 0, tteMin: null, toResetMin: toReset };
      return { perHour: rate, tteMin: Math.max(0, (1 - b.u) / rate * 60), toResetMin: toReset };
    }
    function heatFromPace(p) {
      if (!p || p.tteMin === null || p.tteMin >= p.toResetMin) return 0;
      return Math.max(0, Math.min(100, Math.round((180 - p.tteMin) / 150 * 100)));
    }
    function paceWords(p) {
      if (!p) return '';
      if (p.tteMin === null) return 'Your 5-hour window is not rising right now.';
      var per10 = Math.round(p.perHour / 6 * 100), m = Math.round(p.tteMin);
      var when = m < 1 ? 'less than a minute' : m < 90 ? 'about ' + m + ' minutes' : 'about ' + (Math.round(m / 6) / 10) + ' hours';
      return 'Your 5-hour window is rising about ' + (per10 < 1 ? 'under 1' : per10) + '% every 10 minutes' + (p.tteMin < p.toResetMin ? ', so it would be empty in ' + when + ' (it resets in ' + Math.round(p.toResetMin) + ' min).' : ', which it can keep up until it resets.');
    }
    /* ── COST PER MESSAGE (Ryan, 2026-12-07): measured, not estimated. Each message is one entry: the real 5-hour and weekly readings just before it was sent, and just
       after the reply. The difference is what that message cost. Entries carry the window they belong to (its reset time), so another login's numbers never mix in.
       From the last few entries: the cost per message, whether the last message jumped (1, 1, 2, 2, then 5), how many messages are left at that cost, and
       whether the person's own rhythm would still reach the reset. Weekly gets the same treatment. ── */
    function burnAnalyze(key, log, cur, now, sid) {
      /* key 'five' or 'week'; log = [{t, five:{r,d}, week:{r,d}}]; cur = {u: 0..1 used, r: reset seconds}; d = percentage points. null = not enough measured messages yet */
      var all = log.filter(function (e) { return e[key] && Math.abs(e[key].r - cur.r) < 120 && e.s === sid; }), startup = all.length && all[0].first ? all[0][key].d : null;
      var mine = all.filter(function (e) { return !e.first; });   /* this window, THIS session only, and not its first message (the one-time start-up cost) */
      if (mine.length < 1) return startup === null ? null : { key: key, n: 0, startup: startup, ds: [], level: 'ok', heat: 0, ratio: 0, rate: 0, early: true };
      var last = mine.slice(-6), n = last.length, ds = last.map(function (e) { return e[key].d; });
      var sum = function (a) { return a.reduce(function (x, y) { return x + y; }, 0); };
      var avg6 = sum(ds) / n, avg2 = sum(ds.slice(-2)) / Math.min(2, n), lastD = ds[n - 1];
      var before = ds.slice(0, -1).slice(-4), base = before.length ? sum(before) / before.length : 0;
      var minJump = key === 'week' ? 0.5 : 3;                      /* a jump only counts when it is big: small moves do not matter */
      var accel = before.length >= 2 && lastD >= 2 * base && lastD - base >= minJump;
      var rate = Math.max(avg6, avg2), left = Math.max(0, 100 - cur.u * 100), toResetMin = Math.max(0, (cur.r * 1000 - now) / 60000);
      var res = { key: key, n: n, startup: startup, early: n < 3, ds: ds, lastD: lastD, base: base, rate: rate, left: left, toResetMin: toResetMin, accel: accel, msgsLeft: null, ratio: 0, level: 'ok', heat: 0 };
      if (rate < 0.05) return res;                                   /* under about 0.05 points a message: nothing to project */
      res.msgsLeft = left / rate;
      var gaps = []; for (var i = 1; i < mine.length; i++) gaps.push((mine[i].t - mine[i - 1].t) / 60000);
      gaps = gaps.slice(-5).sort(function (a, b) { return a - b; });
      var gap = gaps.length ? gaps[Math.floor(gaps.length / 2)] : 10; gap = Math.max(4, Math.min(45, gap));
      var possible;
      if (key === 'five') possible = toResetMin / gap;                  /* messages you would send before it resets, at your own rhythm */
      else { var day = mine.filter(function (e) { return now - e.t < 24 * 3600e3; }).length; possible = Math.max(15, day) * (toResetMin / 1440); }
      res.possible = possible; res.gap = gap; res.ratio = possible / Math.max(0.01, res.msgsLeft);
      res.minutesLeft = res.msgsLeft * gap;
      res.heat = Math.min(100, Math.round(res.ratio * 100)); if (accel) res.heat = Math.max(res.heat, 75);
      res.level = (res.ratio >= 1 && n >= 3 && (res.msgsLeft <= 10 || res.ratio >= 1.5)) || res.msgsLeft < 2 ? 'stop' : (res.ratio >= 1 || accel) ? 'warn' : 'ok';
      if (rate < (key === 'week' ? 0.4 : 2) && left > 15 && !accel) { res.level = 'ok'; res.heat = Math.min(res.heat, 30); }   /* cheap messages (under about 2 points of the 5-hour window, 0.4 of the week) are not an event, unless nearly out */
      if (n < 3) { if (res.level === 'stop') res.level = 'warn'; res.heat = Math.min(res.heat, 70); }   /* an early estimate may warn, but the stop pop-up waits for three measured messages */
      return res;
    }
    function burnWords(a, label, resetLabel) {
      if (!a) return '';
      var f = function (x) { return (Math.round(x * 10) / 10).toString(); };
      var su = a.startup !== null && a.startup !== undefined ? 'Starting this session cost ' + f(a.startup) + '% of your ' + label + ' (your instruction files and memory load every time). ' : '';
      if (!a.n) return su.trim();
      if (a.settling) return su + 'The forecast starts after the third message of a session. So far: ' + a.ds.map(f).join('%, ') + '% per message.';
      var costs = a.ds.slice(-4).map(f).join('%, ') + '%';
      var s = su + (a.early ? 'Early estimate: ' : '') + 'Your last ' + Math.min(4, a.n) + ' message' + (Math.min(4, a.n) === 1 ? '' : 's') + ' cost ' + costs + ' of your ' + label + ' (about ' + f(a.rate) + '% each).';
      if (a.accel) s += ' The last one jumped to ' + f(a.lastD) + '% from about ' + f(a.base) + '%: this bench is using a lot more per message now.';
      if (a.msgsLeft !== null) {
        var m = Math.floor(a.msgsLeft);
        s += ' At that cost you have about ' + m + ' message' + (m === 1 ? '' : 's') + ' left' + (a.key === 'five' ? ' (about ' + Math.round(a.minutesLeft) + ' minutes at your pace)' : '') + ', and it ' + resetLabel + '.';
        if (a.ratio >= 1) s += ' You will not reach the reset at this pace without starting a new session.';
      }
      return s;
    }
    var burnLog = (store('amit_coder_burn') || []).slice(-200), jobStart = null, burnQuiet = {};
    function curReading(key) { var w = meter && meter[key]; return w && typeof w.utilization === 'number' && w.resetsAt * 1000 > Date.now() ? { u: w.utilization, r: w.resetsAt } : null; }
    function burnStart() { jobStart = { t: Date.now(), five: curReading('five_hour'), week: curReading('seven_day') }; }
    function burnRecord() {
      var s = jobStart; jobStart = null; if (!s) return;
      var e = { t: Date.now(), s: S.id, first: S.jobs <= 1 }, any = false;
      [['five', 'five_hour'], ['week', 'seven_day']].forEach(function (p) {
        var a = s[p[0]], b = curReading(p[1]);
        if (a && b && Math.abs(a.r - b.r) < 120) { e[p[0]] = { r: b.r, d: Math.max(0, Math.round((b.u - a.u) * 1000) / 10) }; any = true; }
      });
      if (!any) return;
      burnLog.push(e); burnLog = burnLog.slice(-200); store('amit_coder_burn', burnLog);
    }
    function burnNow() {
      var f = curReading('five_hour'), w = curReading('seven_day'), now = Date.now();
      var r = { five: f ? burnAnalyze('five', burnLog, f, now, S && S.id) : null, week: w ? burnAnalyze('week', burnLog, w, now, S && S.id) : null };
      /* the first three messages of a session only measure: nothing changes, nothing warns (Ryan, 2026-12-07) */
      if (!S || S.jobs < 3) [r.five, r.week].forEach(function (a) { if (a) { a.level = 'ok'; a.heat = 0; a.settling = true; } });
      return r;
    }
    /* HEAT-END */
    function gaugeFeed() {
      var G = window.AmitCoderGauge; if (!G || !active) return;   /* the usage ring shows the open bench */
      function win(key) { var w = meter && meter[key]; if (!w) return null; var reset = w.resetsAt * 1000; return reset < Date.now() ? { pct: null, resetsAt: reset, past: true } : { pct: Math.round(w.utilization * 100), resetsAt: reset }; }
      var bench = null;
      if (S) {
        var p = paceNow(Date.now()), hh = S.jobs ? heatFromHistory(S.ctx, fresh0) : 0, hp = heatFromPace(p), bn = burnNow(), hb = Math.max(bn.five ? bn.five.heat : 0, bn.week ? bn.week.heat : 0);
        bench = { pct: Math.max(hh, hb), heatHistory: hh, heatPace: hp, heatCost: hb, ctx: S.ctx || 0, tokens: S.tokens || 0, share: S.jobs ? share(S.units) : null,
          paceText: [burnWords(bn.five, '5-hour window', 'resets in ' + (bn.five ? Math.round(bn.five.toResetMin) : 0) + ' minutes'), burnWords(bn.week, 'weekly allowance', 'resets in ' + (bn.week ? Math.round(bn.week.toResetMin / 1440 * 10) / 10 : 0) + ' days'), paceWords(p)].filter(Boolean).join(' ') };
      }
      G.set({ h5: win('five_hour'), wk: win('seven_day'), bench: bench, readAt: meterAt || 0, model: curModel, mode: curMode });
      if (window.AmitUsage) AmitUsage.set({ bench: bench });   /* this bench's heat goes to the ring in the right menu */
    }

    /* ── session cost and forecast. Tokens are counted as Claude Code reports them; the share of the 5-hour limit is learned, so it is rough ── */
    var S, jobN, lastPct = null, lastPctAt = 0;
    var learned = store('amit_coder_learned') || { pct: 0, units: 0 }, fresh0 = store('amit_coder_freshsize') || 0;
    function newJob() { jobN = { requests: 0, from: null, to: null }; }
    function newTally(id) { S = { id: id, tokens: 0, units: 0, base: { tokens: 0, units: 0 }, jobs: 0, requests: 0, ctx: 0, win: 0, reply: 0, lastAt: 0, pct: 0, first: true }; newJob(); }
    newTally(null);
    var fmt = function (n) { return n >= 1e6 ? (n / 1e6).toFixed(2) + 'M' : n >= 1000 ? Math.round(n / 1000) + 'k' : String(Math.round(n)); };
    var share = function (units) { return learned.pct >= 0.03 && learned.units > 0 ? units * learned.pct / learned.units * 100 : null; };
    var pctText = function (p) { return p < 1 ? 'under 1%' : 'about ' + Math.round(p) + '%'; };
    function track(o, t) {
      if (o.type === 'system' && o.subtype === 'init' && perms() && !name) perms().sessionId(o.session_id);
      if (o.type === 'system' && o.subtype === 'init' && o.session_id !== S.id) { if (S.id === null) S.id = o.session_id; else newTally(o.session_id); }
      if (o.type === 'rate_limit_event') {
        var w = o.rate_limit_info && o.rate_limit_info.unifiedWindows && o.rate_limit_info.unifiedWindows.five_hour;
        if (w) { var now = { u: w.utilization, r: w.resetsAt }; if (!jobN.from) jobN.from = lastPct && t - lastPctAt < 120000 ? lastPct : now; jobN.to = now; lastPct = now; lastPctAt = t; }
      }
      if (o.type === 'stream_event' && !o.parent_tool_use_id && o.event.type === 'message_start') {
        var u = o.event.message.usage || {}, size = (u.input_tokens || 0) + (u.cache_read_input_tokens || 0) + (u.cache_creation_input_tokens || 0);
        S.ctx = size; jobN.requests++;
        if (S.first && size) { S.first = false; if (S.jobs === 0) { fresh0 = size; store('amit_coder_freshsize', size); } }
      }
      if (o.type === 'result') {
        var tok = 0, units = 0, out = 0;
        Object.values(o.modelUsage || {}).forEach(function (m) {
          tok += m.inputTokens + m.outputTokens + m.cacheReadInputTokens + m.cacheCreationInputTokens; out += m.outputTokens;
          units += m.inputTokens + 0.1 * m.cacheReadInputTokens + 2 * m.cacheCreationInputTokens + 5 * m.outputTokens; if (m.contextWindow) S.win = m.contextWindow;
        });
        if (units < S.last) S.base = { tokens: S.tokens, units: S.units };
        var jobUnits = S.base.units + units - S.units;
        S.tokens = S.base.tokens + tok; S.units = S.base.units + units; S.last = units; S.jobs++; S.requests += jobN.requests; S.reply = out / Math.max(1, S.requests); S.lastAt = t;
        if (jobN.from && jobN.to && jobN.from.r === jobN.to.r && jobUnits > 0) {
          var d = Math.max(0, jobN.to.u - jobN.from.u); S.pct += d; learned.pct += d; learned.units += jobUnits;
          if (Date.now() - t < 60000) store('amit_coder_learned', learned);
        }
        newJob(); burnRecord(); drawSession(); burnPopup();
      }
    }
    /* the STOP pop-up: shown after a reply when the measured cost per message means the person will not reach the reset (5-hour or weekly) at their own pace */
    function burnPopup() {
      var bn = burnNow(), hit = null;
      [bn.five, bn.week].forEach(function (a) { if (a && a.level === 'stop' && !hit) hit = a; });
      var old = document.getElementById('cd-burnpop'); if (old) old.remove();
      if (!hit || (burnQuiet[hit.key] && burnLog.length < burnQuiet[hit.key])) return;
      var five = hit.key === 'five', days = Math.round(hit.toResetMin / 144) / 10;
      var ov = document.createElement('div'); ov.id = 'cd-burnpop';
      ov.style.cssText = 'position:fixed;inset:0;z-index:100000;background:rgba(3,10,18,.72);display:flex;align-items:center;justify-content:center;padding:20px';
      var box = document.createElement('div');
      box.style.cssText = 'max-width:560px;background:#0f2338;color:#f0e8d0;border:2px solid #ff6b5a;border-radius:12px;padding:20px 22px;font:15px/1.5 Georgia,serif;box-shadow:0 14px 44px rgba(0,0,0,.65)';
      var h = document.createElement('div'); h.style.cssText = 'font:700 18px Georgia,serif;color:#ff8a7a;margin-bottom:8px';
      h.textContent = five ? 'Stop: you will not reach your 5-hour reset at this pace' : 'Stop: your weekly allowance will run out before it resets at this pace';
      var p = document.createElement('div'); p.textContent = burnWords(hit, five ? '5-hour window' : 'weekly allowance', five ? 'resets in ' + Math.round(hit.toResetMin) + ' minutes' : 'resets in ' + days + ' days');
      var p2 = document.createElement('div'); p2.style.cssText = 'margin-top:8px;opacity:.9'; p2.textContent = 'A long conversation re-reads all of its history with every request, so saving this one and starting a new session brings the cost per message back down. These readings count everything your Claude account used while each message ran, including other windows.';
      var row = document.createElement('div'); row.style.cssText = 'display:flex;gap:10px;margin-top:14px;flex-wrap:wrap';
      var go = document.createElement('button'), stay = document.createElement('button');
      go.textContent = 'Save and start a new session'; stay.textContent = 'Keep going anyway';
      go.style.cssText = 'background:#c9a84c;color:#09141f;font:700 14px Georgia,serif;border:1px solid #e8c56a;border-radius:7px;padding:8px 16px;cursor:pointer';
      stay.style.cssText = 'background:#0f2338;color:#f0e8d0;font:14px Georgia,serif;border:1px solid rgba(201,168,76,.55);border-radius:7px;padding:8px 16px;cursor:pointer';
      go.onclick = function () { ov.remove(); q('tip-new').click(); };
      stay.onclick = function () { burnQuiet[hit.key] = burnLog.length + 5; ov.remove(); };
      row.append(go, stay); box.append(h, p, p2, row); ov.appendChild(box); document.body.appendChild(ov);
    }
    /* what the last message (or the start of this session) really cost, from the readings before and after it */
    /* ONE number for the ring, the session line and the warnings: this bench's history heat or its measured cost heat, whichever is higher */
    function benchHeatNow() {
      var bn = burnNow(), hb = Math.max(bn.five ? bn.five.heat : 0, bn.week ? bn.week.heat : 0);
      return Math.max(S && S.jobs ? heatFromHistory(S.ctx, fresh0) : 0, hb);
    }
    function lastCostText() {
      var mine = burnLog.filter(function (e) { return e.s === S.id; }); if (!mine.length) return '';
      var e = mine[mine.length - 1], f = function (x) { return (Math.round(x * 10) / 10).toString(); }, bits = [];
      if (e.five) bits.push(f(e.five.d) + '% of your 5-hour window'); if (e.week) bits.push(f(e.week.d) + '% of your week');
      return bits.length ? '  ·  ' + (e.first ? 'Starting this session cost ' : 'Last message cost ') + bits.join(', ') : '';
    }
    function drawSession() {
      var line = q('sess'), tip = q('tip');
      if (!S.jobs) { line.textContent = 'This session: nothing used yet'; tip.style.display = 'none'; return; }
      var perJob = Math.max(1, S.requests / S.jobs), cold = Date.now() - S.lastAt > 60 * 60000;
      var warm = perJob * (0.1 * S.ctx + 5 * S.reply), next = cold ? warm + 1.9 * S.ctx : warm, used = share(S.units), np = share(next);
      line.textContent = 'This session: ' + fmt(S.tokens) + ' tokens' + (used === null ? '' : ', ' + pctText(used) + ' of the 5-hour limit') +
        '  ·  Next message: ' + (np === null ? fmt(S.ctx) + ' of history goes with it (a % appears once the meter has moved enough to learn from)' : pctText(np) + ' of the 5-hour limit (rough)') +
        lastCostText() + '  ·  Bench heat ' + benchHeatNow() + '%' + (paceNow(Date.now()) ? '  ·  ' + paceWords(paceNow(Date.now())) : '');
      var advice = '';
      if (fresh0 && S.ctx > fresh0 * 1.2) {
        var startCost = 2 * fresh0, saved = 0.1 * (S.ctx - fresh0), after = Math.ceil(startCost / saved);
        if (cold && 2 * S.ctx > startCost) advice = 'This session has been quiet over an hour, so continuing means saving its whole history again. Starting fresh is likely cheaper.';
        else if (after <= 10) advice = 'This session is getting heavy. A fresh one should pay for itself after about ' + after + ' requests (about ' + Math.max(1, Math.round(after / perJob)) + ' messages like yours).';
      }
      var pn = paceNow(Date.now()), hh = heatFromHistory(S.ctx, fresh0), hp = heatFromPace(pn), bn = burnNow(), hb = Math.max(bn.five ? bn.five.heat : 0, bn.week ? bn.week.heat : 0), hot = Math.max(hh, hb);
      var bad = [bn.five && bn.five.level !== 'ok' ? bn.five : null, bn.week && bn.week.level !== 'ok' ? bn.week : null].filter(Boolean).sort(function (a, b) { return (b.level === 'stop') - (a.level === 'stop'); })[0];
      if (bad) advice = burnWords(bad, bad.key === 'five' ? '5-hour window' : 'weekly allowance', bad.key === 'five' ? 'resets in ' + Math.round(bad.toResetMin) + ' minutes' : 'resets in ' + Math.round(bad.toResetMin / 144) / 10 + ' days') + (bad.level === 'stop' ? '' : ' Finish this piece, then save and start a new session.');
      else if (hp >= 66 && hot < 66) advice = 'Your account is using its 5-hour window quickly right now (this counts everything on the account, other windows too). ' + paceWords(pn);
      else if (hot >= 100) advice = (hp >= hh && pn ? paceWords(pn) + ' ' : 'Every message now re-reads about ' + fmt(S.ctx) + ' of history before it does anything. ') + 'This is burning your allowance fast. Save and start a new session now.';
      else if (hot >= 66) advice = 'This session is getting expensive' + (pn && hp >= hh ? ': ' + paceWords(pn) : ' (about ' + fmt(S.ctx) + ' of history is re-read with every request)') + ' Finish this piece, then save and start a new session.';
      else if (S.win && S.ctx / S.win >= 0.7) advice = 'This session is nearly full and will soon be condensed. Save it and start a new one.';
      tip.style.display = advice ? 'flex' : 'none'; tip.querySelector('span').textContent = advice; tip.style.color = hot >= 100 ? '#ff8a7a' : '';
      gaugeFeed();
    }
    repeat(drawSession, 30000);

    /* ── what Claude Code reports ── */
    function claude(o, t) {
      if (o.type === 'system' && o.subtype === 'init' && extra > 0 && (!run || run.over)) {   // a message sent late is answered as its own job
        extra = 0; run = { p0: performance.now(), open: 0, text: '' }; blocks = {}; detailsButton(); controls(); watchStart();
      }
      if (o.type === 'stream_event' && o.event && o.event.type === 'content_block_start') watchStep(o.event.content_block.type === 'text' ? 'Writing the answer' : o.event.content_block.type === 'thinking' ? 'Thinking' : '');
      else if (o.type === 'stream_event' || o.type === 'user' || o.type === 'system') watchStep('');
      if (o.type === 'rate_limit_event') {
        var w = o.rate_limit_info && o.rate_limit_info.unifiedWindows;
        if (w && w.five_hour && Date.now() - t < 120000) paceAdd(w.five_hour, Date.now());   // live readings only, never replayed old ones
        if (w && t >= meterAt) { for (var k in w) if (w[k] && typeof w[k].utilization === 'number') meter[k] = w[k]; meterAt = t; store('amit_coder_meter', { meter: meter, at: t }); drawMeter(); }
        return;
      }
      if (o.type === 'system') {
        if (o.subtype === 'init') {
          curModel = String(o.model || ''); curMode = String(o.permissionMode || ''); q('info').textContent = ''; gaugeFeed();
          fold('Session ready: ' + o.model, JSON.stringify(o, null, 2), t);
        } else if (o.subtype === 'hook_response' && o.outcome && o.outcome !== 'success') fold('A hook had a problem: ' + (o.hook_name || o.hook_event) + ' (' + o.outcome + ')', o.output || o.stderr || o.stdout || '(no output)', t);
        return;
      }
      if (o.type === 'stream_event') {
        var e = o.event, key = (o.parent_tool_use_id || '') + ':' + e.index;
        if (e.type === 'content_block_start') {
          var c = e.content_block;
          if (c.type === 'text') blocks[key] = { el: row('say', '', t), kind: 'text', full: '' };
          else if (c.type === 'thinking' || c.type === 'redacted_thinking') blocks[key] = { el: row('think', 'Thinking… ', t), kind: 'think' };
          else if (c.type === 'tool_use') { var f = fold('🔧 ' + c.name + ' (preparing)', '', t); tools[c.id] = { f: f, name: c.name }; blocks[key] = { kind: 'tool', f: f, json: '' }; }
        } else if (e.type === 'content_block_delta') {
          var b = blocks[key], dl = e.delta; if (!b) return;
          if (dl.type === 'text_delta') { b.full = (b.full || '') + dl.text; b.el.textContent = actVisible(b.full); }
          else if (dl.type === 'thinking_delta') b.el.textContent += dl.thinking;
          else if (dl.type === 'input_json_delta') { b.json += dl.partial_json; b.f.p.textContent = b.json; }
          follow();
        } else if (e.type === 'content_block_stop') {
          var sb = blocks[key];
          if (sb && sb.kind === 'text' && sb.full && sb.full.indexOf(ACT_OPEN) >= 0) sb.el.textContent = actTake(sb.full);
        }
        return;
      }
      if (o.type === 'assistant') {
        (o.message.content || []).forEach(function (c) {
          if (c.type !== 'tool_use') return;
          if (watch) watch.count++;
          watchStep(stepWords(c));
          var x = tools[c.id] || (tools[c.id] = { f: fold('', '', t), name: c.name });
          x.f.s.textContent = '🔧 ' + c.name + '  ' + short(argOf(c.input), 120); x.f.p.textContent = 'SENT TO THE TOOL:\n' + JSON.stringify(c.input, null, 2); x.start = t;
        });
        return;
      }
      if (o.type === 'user') {
        var content = o.message && o.message.content;
        if (Array.isArray(content)) content.forEach(function (r) {
          if (r.type !== 'tool_result') return;
          watchStep(r.is_error ? 'A step did not work. Amit is deciding what to do next.' : '');
          var x = tools[r.tool_use_id], body = resultText(r.content), took = x && x.start ? ' in ' + secs(t - x.start) + 's' : '';
          fold((r.is_error ? '✖ Problem from ' : '✔ Result from ') + (x ? x.name : 'tool') + took + ': ' + short(body, 90), body, t);
        });
        return;
      }
      if (o.type === 'control_request' && o.request.subtype === 'can_use_tool') { permission(o, t); return; }
      if (o.type === 'result') {
        replyFinished(); if (!o.is_error) remember();
        end(); var u = o.usage || {};
        row('done', (o.is_error ? 'Ended with a problem (' + o.subtype + ')' : 'Finished') + ' · your stopwatch ' + (run ? secs(run.done) : '–') + 's · Claude Code\'s own count ' + secs(o.duration_ms || 0) + 's · ' + o.num_turns + ' turn(s)\nTokens: new input ' + (u.input_tokens || 0) + ', written to cache ' + (u.cache_creation_input_tokens || 0) + ', read from cache ' + (u.cache_read_input_tokens || 0) + ', output ' + (u.output_tokens || 0), t);
        var fill = function (cls, text) { if (run && run.reply) { run.reply.textContent = text; run.reply.className = 'what ' + cls; q('logmsgs').appendChild(run.reply.parentNode); } else row(cls, text, t, true); };
        if (o.is_error) fill('err', o.result || 'The job ended early (' + o.subtype + ').'); else { var shownText = actTake(o.result || ''); fill('say', shownText || (o.result ? 'The steps are on the right of the screen.' : '(no reply text)')); }
        q('logmsgs').scrollTop = q('logmsgs').scrollHeight;
        var had = all.slice();
        loadProjects(function () { var made = all.filter(function (p) { return had.indexOf(p) < 0; }); if (had.length && made.length === 1 && !chosen) pick(made[0]); });
        readAloud(o.is_error ? 'The job ended with a problem. ' + (o.result || '') : o.result); voiceLine();
        if (wantNew) { wantNew = false; if (!o.is_error) setTimeout(function () { fresh(false); }, 2500); }
      }
    }

    /* 2026-12-27: what was worked on, for the welcome back. Only the project and focus name, never the conversation itself. */
    var workedOn = '';
    function remember() {
      if (workedOn && window.amitRemember) window.amitRemember(actDb(), { app: 'AmitCoder', area: 'Craft', text: 'Worked on ' + workedOn, topic: workedOn, leftOff: workedOn, ref: workedOn });
    }

    function showWhere(d) {
      workedOn = (d && d.title) || workedOn;
      /* the boxes in the header already say project and focus, so the old "Working on" note is gone: the folder it saves to is the boxes' hover note, and only the "which project?" question still shows */
      q('where-text').textContent = (d && d.ask) ? 'Which project is this? Choose it so it saves in the right place.' : '';
      var whoBox = q('where').querySelector('.who'); if (whoBox) whoBox.title = d && d.title ? 'Saving to: ' + d.folder : '';
      q('where').classList.toggle('ask-name', !!(d && d.ask));
      projectShown(d && d.title);
      /* the bench is named by its project and focus: the tab and the big header on the left both show it (2026-12-07) */
      benchNow();
    }
    var lastN = 0, past = { running: false, asks: {} }, pastTimer = null;
    function rememberPast(e) {
      var o = e.data || {};
      if (e.kind === 'local' && o.ended) past = { running: false, asks: {} };
      if (e.kind !== 'claude') return;
      if (o.type === 'system' && o.subtype === 'init') { past.running = true; if (S.id === null) S.id = o.session_id; }
      if (o.type === 'result') past = { running: false, asks: {} };
      if (o.type === 'control_request' && o.request && o.request.subtype === 'can_use_tool') past.asks[o.request_id] = o;
      if (o.type === 'user' && o.message && Array.isArray(o.message.content)) o.message.content.forEach(function (r) { if (r.type === 'tool_result') Object.keys(past.asks).forEach(function (id) { if (past.asks[id].request.tool_use_id === r.tool_use_id) delete past.asks[id]; }); });
    }
    function pickUp(words) { run = { p0: performance.now(), open: 0, text: '' }; blocks = {}; detailsButton(); controls(); watchStart(); watchStep(words); }
    function recover() {
      pastTimer = null;
      if (!past.running || (run && !run.over)) return;
      row('quiet', 'Amit is still working on your earlier message. Earlier lines are not shown here, but nothing was lost.', 0, true);
      pickUp('Still working on your earlier message');
      Object.keys(past.asks).forEach(function (id) { permission(past.asks[id], Date.now()); });
    }
    function onEvent(e) {
      if (e.n) { if (e.n <= lastN) return; lastN = e.n; }
      if (e.kind === 'permissions') {
        if (!name) { if (perms()) perms().engineSays(e.data, e.t); return; }
        var pd = e.data || {};   /* another bench: when its engine has no permission set yet, give it the person's own set */
        if (!(pd.choices && pd.letter) && perms() && perms().applyFor) perms().applyFor(LINK, pd.session);
        return;
      }
      if (e.kind === 'session') { showWhere(e.data); return; }
      if (e.kind === 'press') { if (!e.t || e.t >= openedAt - 3000) pressed(e.data && e.data.button); return; }
      if (e.kind === 'popup') { if (!e.t || e.t >= openedAt - 3000) popupNews(e.data, e.t); return; }
      if (e.kind === 'level') { level = IDS.indexOf(e.data.level); drawLevel(); return; }
      if (e.kind === 'understand') { understand = UIDS.indexOf(e.data.level); drawUnderstand(); return; }
      if (e.t && e.t < openedAt - 3000) { rememberPast(e); if (!pastTimer) pastTimer = setTimeout(recover, 1500); return; }                    // what happened before this page was opened is not replayed
      if (e.kind === 'history') {
        watchHide(); extra = 0; run = null; closeDetails(); q('logmsgs').textContent = ''; extras().forEach(function (b) { b.classList.remove('used'); }); controls();
        row('quiet', 'Opened an earlier session. Type to continue it.' + (e.data.older ? ' (' + e.data.older + ' earlier message(s) are not shown, but they are still part of the session.)' : ''), 0, true);
        (e.data.turns || []).forEach(function (t) { row('you', t.you, 0, true); if (t.reply) row('say', t.reply, 0, true); });
        q('logmsgs').scrollTop = q('logmsgs').scrollHeight; return;
      }
      if (e.kind === 'claude') {
        if ((!run || run.over) && e.data.type === 'stream_event' && watch && watch.state === 'stop') { watchHide(); pickUp('The connection is back and the job is still running'); }
        track(e.data, e.t); claude(e.data, e.t); return;
      }
      if (e.kind === 'stderr') { row('err', e.data.msg, e.t); return; }
      row('quiet', e.data.msg, e.t); if (e.data.ended) { if (run && !run.over) { row('err', e.data.msg, e.t, true); watchStopped('This job stopped', e.data.msg, S.id); } end(); }
    }

    function fresh(resume) {
      var carry = (!resume && chosen) ? { p: chosen, f: q('topic').value } : null;   /* a new bench starts on the project and focus you were on, so it is saved in the right place */
      focusDirty = false; wantNew = false; end(); watchHide(); extra = 0; run = null; closeDetails(); q('logmsgs').textContent = ''; extras().forEach(function (b) { b.classList.remove('used'); });
      if (!resume) { newTally(null); drawSession(); showWhere(null); }
      if (!resume && perms() && !name) perms().newSessionStarting();
      link().newSession(Object.assign({ resume: !!resume }, opts())).then(function (ok) { if (!ok) row('err', 'That could not be started. ' + link().lastError(), 0, true); else if (carry) link().name(carry.p, carry.f); controls(); });
    }
    /* CONTINUE FROM LAST BENCH: opens the most recent earlier conversation. Its project and focus come back with it, because the engine tells the page its name. */
    function continueLast() {
      if (run && !run.over && !window.confirm('Amit is still working. Stop and continue the last bench instead?')) return;
      link().sessions().then(function (list) {
        if (!Array.isArray(list) || !list.length) { row('quiet', 'There is no earlier bench to continue yet.', 0, true); return; }
        var pick = list.filter(function (s) { return s.id !== S.id; })[0] || list[0];
        end(); watchHide(); extra = 0; run = null; closeDetails(); newTally(null); drawSession();
        link().open(pick.id, opts()).then(function (ok) { if (!ok) row('err', 'That bench could not be opened. ' + link().lastError(), 0, true); controls(); });
      });
    }

    /* ── earlier sessions ── */
    var every = [];
    function showList() {
      var l = q('list'), find = q('find').value.toLowerCase(), byName = q('sort').value === 'name'; l.textContent = '';
      every.filter(function (s) { return (s.title + ' ' + s.first).toLowerCase().includes(find); })
        .sort(function (x, y) { return byName ? ((x.title || '￿').localeCompare(y.title || '￿') || y.at - x.at) : y.at - x.at; })
        .forEach(function (s) {
          var b = document.createElement('button'), t = document.createElement('b'), m = document.createElement('small'), busy = Date.now() - s.at < 10 * 60000, sure = false;
          t.textContent = s.title || s.first || '(no title)';
          m.textContent = new Date(s.at).toLocaleString([], { weekday: 'short', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' }) + ' · ' + s.where + ' · ' + s.messages + ' message(s)' + (busy ? ' · used in the last 10 minutes' : '') + (s.title ? ' · began: ' + s.first : '');
          b.append(t, m);
          b.onclick = function () {
            if (run && !run.over) { m.textContent = 'Wait for the current job to finish first.'; return; }
            if (busy && !sure) { sure = true; m.textContent = 'This one may still be open somewhere. Using it in two places at once can tangle it. Press again to open it anyway.'; return; }
            q('past').hidden = true; newTally(null); drawSession(); link().open(s.id, opts()).then(function (ok) { if (!ok) row('err', 'That session could not be opened. ' + link().lastError(), 0, true); });
          };
          l.appendChild(b);
        });
      if (!l.children.length) l.textContent = 'No session matches.';
    }
    q('past-open').onclick = function () {
      q('past').hidden = false; q('list').textContent = 'Loading…';
      link().sessions().then(function (all) { if (!Array.isArray(all)) { q('list').textContent = 'The list could not be read.'; return; } every = all; showList(); });
    };
    q('past-close').onclick = function () { q('past').hidden = true; };
    q('details-min').onclick = closeDetails;
    q('find').oninput = showList; q('sort').onchange = showList;

    /* ── project menu: type to narrow it; only existing projects can be chosen ── */
    var inp = q('project'), drop = q('drop'), all = [], at = 0, chosen = '';
    var plain = function (s) { return s.toLowerCase().replace(/[^a-z0-9]/g, ''); };
    function loadProjects(then) { if (!ready) return; link().projects().then(function (p) { if (Array.isArray(p)) all = p.slice().sort(function (a, b) { return a.localeCompare(b); }); if (then) then(); }); }
    var matches = function () { return all.filter(function (p) { return plain(p).includes(plain(inp.value === chosen ? '' : inp.value)); }); };
    function draw() {
      var m = matches(); at = Math.max(0, Math.min(at, m.length - 1)); drop.textContent = '';
      m.forEach(function (p, i) { var d = document.createElement('div'); d.textContent = p; if (i === at) d.className = 'on'; d.onmousedown = function (e) { e.preventDefault(); pick(p); }; drop.appendChild(d); });
      if (!m.length) { var d = document.createElement('div'); d.textContent = 'No project matches. (New project is not built yet.)'; drop.appendChild(d); }
      drop.hidden = false; var on = drop.querySelector('.on'); if (on) on.scrollIntoView({ block: 'nearest' });
    }
    function pick(p) {
      drop.hidden = true;
      var sent = q('topic').value; link().name(p, sent).then(function (ok) { if (ok) { if (q('topic').value === sent) focusDirty = false; chosen = p; inp.value = p; inp.blur(); fitWho(); tabFollowsBoxes(); } else { inp.value = chosen; q('where-text').textContent = 'That could not be saved as the name.'; } });
    }
    /* the boxes are exactly as wide as what they hold: the text is measured in the box's own font */
    var measure = document.createElement('canvas').getContext('2d');
    function fitBox(el) {
      var cs = getComputedStyle(el), txt = el.value || el.placeholder || '';
      if (el.value && cs.textTransform === 'uppercase') txt = txt.toUpperCase();
      measure.font = cs.fontWeight + ' ' + cs.fontSize + ' ' + cs.fontFamily;
      el.style.width = Math.ceil(measure.measureText(txt).width + (parseFloat(cs.letterSpacing) || 0) * txt.length + 36) + 'px';
    }
    function fitWho() { fitBox(inp); fitBox(q('topic')); }
    /* the bench's tab and the boxes say the same thing, immediately: the chosen project and whatever focus is typed (2026-12-07) */
    function tabFollowsBoxes() { benchNow(); }

    /* the tab bar learns this bench's name from its boxes (the manager at the bottom keeps the list) */
    function benchNow() { MGR.label(name, chosen, q('topic').value.trim()); }
    if (document.fonts && document.fonts.ready) document.fonts.ready.then(fitWho);
    /* focusDirty: words typed in the Focus box that the engine does not have yet. While it is true, an update from the engine (which only knows the project) must not blank the box (v0.29: speaking after typing the focus made it vanish) */
    var focusDirty = false, focusTimer = null;
    function saveFocus() {
      clearTimeout(focusTimer); if (!chosen || !focusDirty) return; var v = q('topic').value;
      link().name(chosen, v).then(function (ok) { if (ok && q('topic').value === v) focusDirty = false; });
    }
    function projectShown(title) {
      var parts = String(title || '').split(' - '); chosen = title ? parts[0] : '';
      if (document.activeElement !== inp) inp.value = chosen;
      if (document.activeElement !== q('topic') && !focusDirty) q('topic').value = parts.slice(1).join(' - ');
      fitWho();
    }
    inp.onfocus = function () { inp.select(); at = 0; if (all.length) draw(); loadProjects(draw); };
    inp.oninput = function () { at = 0; draw(); fitWho(); };
    q('topic').addEventListener('input', function () { focusDirty = true; fitWho(); tabFollowsBoxes(); clearTimeout(focusTimer); focusTimer = setTimeout(saveFocus, 900); }); q('topic').addEventListener('blur', saveFocus); fitWho();
    inp.onblur = function () { drop.hidden = true; inp.value = chosen; };
    inp.onkeydown = function (e) {
      if (e.key === 'ArrowDown') { at++; draw(); e.preventDefault(); } else if (e.key === 'ArrowUp') { at--; draw(); e.preventDefault(); }
      else if (e.key === 'Enter') { var m = matches(); if (m[at]) pick(m[at]); e.preventDefault(); } else if (e.key === 'Escape') inp.blur();
    };
    q('topic').onkeydown = function (e) { if (e.key === 'Enter' && chosen) { pick(chosen); e.target.blur(); } };

    /* ── buttons ── */
    q('send').onclick = function () { send(); };
    q('cap').onclick = capture;
    q('add').onclick = function () { q('file').click(); };
    q('file').onchange = function () { picFiles(Array.prototype.slice.call(this.files)); this.value = ''; };
    q('box').addEventListener('paste', function (e) { var f = Array.prototype.slice.call((e.clipboardData && e.clipboardData.items) || []).filter(function (i) { return i.kind === 'file'; }).map(function (i) { return i.getAsFile(); }).filter(Boolean); if (f.length) { e.preventDefault(); picFiles(f); } });
    root.addEventListener('dragover', function (e) { if (e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types, 'Files') >= 0) e.preventDefault(); });
    root.addEventListener('drop', function (e) { if (e.dataTransfer && e.dataTransfer.files.length) { e.preventDefault(); picFiles(e.dataTransfer.files); } });
    extras().forEach(function (b) { b.onclick = function () { send(b); }; });
    q('box').onkeydown = function (e) { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); if (!e.repeat) send(); } };
    // the box is one line tall and grows a line at a time (up to about eight), then scrolls
    var boxLast = null;
    function growBox() { var b = q('box'); if (!b.offsetParent) return; if (!b.value) { b.style.height = '38px'; b.style.overflowY = 'hidden'; return; } b.style.height = 'auto'; var need = b.scrollHeight + 2, h = Math.max(38, Math.min(need, 200)); b.style.height = h + 'px'; b.style.overflowY = need > 200 ? 'auto' : 'hidden'; }
    q('box').addEventListener('input', growBox);
    repeat(function () { var b = q('box'); if (b.value !== boxLast) { boxLast = b.value; growBox(); } }, 150);
    q('stop').onclick = function () {
      var mine = run; row('quiet', '■ Stop pressed', 0, true); link().stop();
      setTimeout(function () { if (mine && run === mine && !mine.over) { watchStopped('Stopped', 'Nothing answered the Stop, so this page has let that job go. You can type again.', S.id); end(); } }, 5000);
    };
    q('contvis').onclick = continueLast;
    q('resume').onclick = function () { fresh(true); };
    q('tip-new').onclick = function () { if (run && !run.over) return; wantNew = true; send(barBtn('save')); };
    q('model').onchange = q('effort').onchange = q('hooks').onchange = function () { row('quiet', 'The new setting applies in a new bench or after Resume last.', 0, true); };

    /* ── the connection ── */
    function connection(x) {
      var was = ready; ready = x.code === 'local-ready';
      if (ready) { if (!was) { q('info').textContent = ''; loadProjects(); if (!name) { setTimeout(askLevel, 200); if (perms()) perms().connected(); } else setTimeout(function () { LINK.permissions(); }, 250); } }
      else {
        if (was && run && !run.over) { row('err', 'This job stopped: the connection to your computer was interrupted. Some steps may already be done.', 0, true); watchStopped('This job stopped: the connection was interrupted', 'The clock has stopped. Some steps may already be done, so check before anything is done again.', S.id); end(); }
        q('info').textContent = x.code === 'checking' ? 'Checking the connection…' : x.code === 'signed-out' ? 'Sign in to connect to your computer.' : 'Not connected. ' + (x.missing || []).join(' ');
      }
      if (!ready) { if (micOn) micDown('The microphone is off because the connection was lost.'); speaking = false; }
      controls(); drawLevel(); drawUnderstand(); voiceLine();
    }
    /* UPDATE CHECK (v0.15, 2026-12-02, Ryan's instruction). Before this it asked every 60 seconds, and it showed a banner that could never
       clear when the label inside this file differed from the ?v= on the page's script line. Now:
       - it checks ONCE when the page opens (and again only when the person returns to the tab after an hour or more); no timer;
       - the version that is loaded is read from this script's own address (?v=), so a wrong label cannot cause a false alarm;
       - if a newer one is published and nothing has been typed and no job is running, the page reloads itself ONCE, so nobody presses a button;
       - if work is in progress, the small banner is shown instead and the person chooses when to load it;
       - a reload that still finds "newer" is never repeated (remembered for this tab), so it can never loop. */
    var lastCheck = 0;
    function loadedVersion() {
      var s = document.querySelector('script[src*="amit_coder_screen.js"]'), m = s && (s.getAttribute('src') || '').match(/[?&]v=([0-9.]+)/);
      return m ? parseFloat(m[1]) : parseFloat(window.AmitCoderScreen.version);
    }
    function reloadNow() { location.replace(location.pathname + '?v=' + Date.now() + location.hash); }
    function checkNewer() {
      if (!/^http/.test(location.protocol) || !q('newer').hidden) return;
      lastCheck = Date.now();
      fetch(location.pathname + '?check=' + Date.now(), { cache: 'no-store' }).then(function (r) { return r.ok ? r.text() : ''; }).then(function (t) {
        var m = t.match(/amit_coder_screen\.js\?v=([0-9.]+)/);
        if (!m || !(parseFloat(m[1]) > loadedVersion())) return;
        var tried = ''; try { tried = sessionStorage.getItem('amitCoderReloadedFor') || ''; } catch (e) {}
        if (tried === m[1]) return;                                   // already reloaded for this version: do not loop, do not nag
        var working = !!(run && !run.over) || !!(q('box') && q('box').value.trim());
        if (working) { q('newer').hidden = false; return; }           // never reload over unsent words or a running job
        try { sessionStorage.setItem('amitCoderReloadedFor', m[1]); } catch (e) {}
        reloadNow();
      }).catch(function () {});
    }
    q('newer-go').onclick = reloadNow;
    if (!name) {   /* one check for the whole page: the main bench */
      setTimeout(checkNewer, 1500);
      document.addEventListener('visibilitychange', function () { if (document.visibilityState === 'visible' && Date.now() - lastCheck > 3600000) checkNewer(); });
    }
    // permission sets (Helper 2.46 and newer); until the computer answers, the older three choices stay
    if (perms() && !name) perms().mountSession(q('perm'), { supported: function () { q('levels').style.display = 'none'; } });
    var offState = link().onState(connection); link().onEvent(onEvent);
    showWhere(null); drawSession(); drawMeter(); connection(link().state()); link().refresh();
    /* what the manager may do with this bench */
    inst.actAPI = function () { return actAPI; };
    inst.busy = function () { return !!(run && !run.over); };
    inst.needs = function () { return !!paneId; };
    inst.reset = function () { fresh(false); };
    inst.setActive = function (on) {
      active = !!on;
      if (!on) { if (micOn) micStop(); if (speaking) { try { link().sayStop(); } catch (e) {} speaking = false; } }
      else { controls(); voiceLine(); drawMeter(); drawSession(); growBox(); }
    };
    inst.destroy = function () {
      dead = true; timers.forEach(clearInterval); watchHide(); clearInterval(capTimer);   /* the work-status timer and any screen-capture polling */
      try { document.removeEventListener('keydown', onDocKey, true); window.removeEventListener('pagehide', onPageHide); } catch (e) {}
      if (offState) { try { offState(); } catch (e) {} }   /* no more connection news for a closed bench */
      if (micOn) micStop(); if (partWhere && partWhere.parentNode) partWhere.parentNode.removeChild(partWhere); if (root.parentNode) root.parentNode.removeChild(root);
    };
    return inst;
  }

  /* ───────── THE BENCH MANAGER: the tabs. One list, one place; the page only draws what this gives it. ─────────
     A record is { name, project, focus }: name is the bench's engine ('' = the main one, b2, b3 ...). Switching only shows one instance and hides the rest. */
  var MKEY = 'amit_coder_benches_v2';
  var MG = { list: [{ name: '', project: '', focus: '' }], cur: 0, next: 2, host: null, parked: false };
  try { var ms = JSON.parse(localStorage.getItem(MKEY) || 'null'); if (ms && Array.isArray(ms.list) && ms.list.length && ms.list.every(function (r) { return r && typeof r.name === 'string' && /^([a-z0-9]{1,12})?$/.test(r.name); })) { MG.list = ms.list; MG.cur = Math.min(ms.cur || 0, ms.list.length - 1); MG.next = ms.next || 2; MG.parked = !!ms.parked; } } catch (e) {}
  function mgSave() { try { localStorage.setItem(MKEY, JSON.stringify({ list: MG.list, cur: MG.cur, next: MG.next, parked: MG.parked })); } catch (e) {} }
  function mgHost(name) { return MG.host && MG.host.querySelector('.cd-bench-host[data-bench="' + name + '"]'); }
  var mgLastDraw = '';
  function mgDraw(force) {
    if (!window.codingBenchesDraw) return;
    var items = MG.list.map(function (r) { var i = INST[r.name]; return { label: r.focus || r.project || '', title: [r.project, r.focus].filter(Boolean).join(' – '), busy: !!(i && i.busy()), needs: !!(i && i.needs()) }; });
    var sig = JSON.stringify(items) + MG.cur; if (!force && sig === mgLastDraw) return; mgLastDraw = sig;
    window.codingBenchesDraw(items, MG.cur);
  }
  function mgMount(rec) {
    var h = mgHost(rec.name);
    if (!h) { h = document.createElement('div'); h.className = 'cd-bench-host'; h.setAttribute('data-bench', rec.name); MG.host.appendChild(h); }
    if (!INST[rec.name]) INST[rec.name] = build(rec.name);
    if (INST[rec.name].root.parentNode !== h) h.appendChild(INST[rec.name].root);
    return INST[rec.name];
  }
  function mgPlaceWhere() {   /* the open bench's Project and Focus boxes sit in the page header; every other bench keeps its own inside it */
    Object.keys(INST).forEach(function (n) {
      var i = INST[n], w = i.partWhere; if (!w) return;
      if (n === ACTIVE && WHERE_HOST) { if (w.parentNode !== WHERE_HOST) WHERE_HOST.appendChild(w); }
      else if (w.parentNode !== i.root) i.root.insertBefore(w, i.root.firstChild);
    });
    /* the header holds ONLY the open bench’s boxes: any other set (a closed bench’s, or a copy left by a page rebuild) goes back to its bench or is removed */
    if (WHERE_HOST) Array.prototype.slice.call(WHERE_HOST.children).forEach(function (c) {
      if (c.id !== 'cd-where' || (INST[ACTIVE] && c === INST[ACTIVE].partWhere)) return;
      var owner = Object.keys(INST).filter(function (n) { return INST[n].partWhere === c; })[0];
      if (owner === undefined) c.parentNode.removeChild(c); else INST[owner].root.insertBefore(c, INST[owner].root.firstChild);
    });
  }
  function mgShow(i) {
    if (i < 0 || i >= MG.list.length) return;
    MG.cur = i; ACTIVE = MG.list[i].name;
    MG.list.forEach(function (r, k) {
      var h = mgHost(r.name), inst = INST[r.name];
      if (h) h.hidden = k !== i;
      if (inst) { inst.setActive(k === i); if (r.name && window.AmitCoderLink.setBackground) window.AmitCoderLink.setBackground(r.name, k !== i); }
    });
    mgPlaceWhere(); mgSave(); mgDraw(true);
    var box = INST[ACTIVE] && INST[ACTIVE].root.querySelector('#cd-box'); if (box) setTimeout(function () { try { box.focus(); } catch (e) {} }, 50);
  }
  function mgInit(host) {
    if (MG.host && MG.host !== host) { while (MG.host.firstChild) host.appendChild(MG.host.firstChild); }
    var first = !MG.host; MG.host = host;
    if (!first) return;
    // the main bench is always built (it owns the shared preferences), even when its tab was closed
    if (!MG.list.some(function (r) { return r.name === ''; })) { INST[''] = build(''); var mh = document.createElement('div'); mh.className = 'cd-bench-host'; mh.setAttribute('data-bench', ''); mh.hidden = true; host.appendChild(mh); mh.appendChild(INST[''].root); MG.parked = true; }
    MG.list.forEach(mgMount);
    ACTIVE = MG.list[MG.cur].name; mgShow(MG.cur);
    setInterval(function () { mgDraw(false); }, 1500);   /* the running and waiting marks on the tabs */
  }
  var MGR = {
    label: function (name, project, focus) { var r = MG.list.filter(function (x) { return x.name === name; })[0]; if (!r) return; if (r.project === project && r.focus === focus) return; r.project = project; r.focus = focus; mgSave(); mgDraw(false); },
    go: function (i) { if (i !== MG.cur) mgShow(i); },
    add: function () {
      var rec;
      if (!(MG.parked && INST['']) && window.AmitCoderLink.benches && !window.AmitCoderLink.benches()) { window.alert('The Amit Helper on this computer is too old to run several benches at once, and would mix them up. It updates itself when you next open the Hub signed in; then press Add bench again.'); return; }
      if (MG.parked && INST['']) { rec = { name: '', project: '', focus: '' }; MG.parked = false; MG.list.push(rec); var ph = mgHost(''); if (ph) ph.hidden = false; INST[''].reset(); }   /* the closed main bench is reused first */
      else { rec = { name: 'b' + MG.next++, project: '', focus: '' }; MG.list.push(rec); mgMount(rec); }
      mgShow(MG.list.length - 1);
    },
    close: function (i) {
      var rec = MG.list[i]; if (!rec) return;
      var inst = INST[rec.name];
      if (inst && inst.busy() && !window.confirm('Amit is still working in this bench. Stop it and close it?')) return;
      if (inst && inst.busy()) { try { window.AmitCoderLink.forBench(rec.name).stop(); } catch (e) {} }
      var wasCur = MG.cur;
      MG.list.splice(i, 1);
      if (rec.name) { if (inst) { inst.destroy(); delete INST[rec.name]; } var h = mgHost(rec.name); if (h && h.parentNode) h.parentNode.removeChild(h); window.AmitCoderLink.closeBench(rec.name); }
      else { MG.parked = true; var mh = mgHost(''); if (mh) mh.hidden = true; if (inst) { inst.setActive(false); if (inst.partWhere && inst.partWhere.parentNode !== inst.root) inst.root.insertBefore(inst.partWhere, inst.root.firstChild); } }
      if (!MG.list.length) { MGR.add(); return; }                       // always at least one bench
      mgShow(wasCur > i ? wasCur - 1 : (wasCur === i ? Math.min(i, MG.list.length - 1) : wasCur));
    }
  };
  window.CodingBenches = { go: function (i) { MGR.go(i); }, add: function () { MGR.add(); }, close: function (i) { MGR.close(i); } };
  var act = function () { var i = INST[ACTIVE]; return i && i.actAPI && i.actAPI(); };

  window.AmitCoderScreen = {
    version: '0.62',   // keep equal to the ?v= on the script line in AmitCoder.html (the update check reads the script address; this is only the fallback)
    mount: function (host) {
      if (!host || !window.AmitCoderLink) return;
      try { mgInit(host); } catch (e) { window.AmitCoderScreen.lastError = (e && e.stack) || String(e); throw e; }   /* the test and a person looking in the console can read why a bench did not build */
    },
    /* the preferences go into Overview > Settings (prefsHost, the main bench's, once) and the open bench's Project/Topic boxes into the Coding header (whereHost) */
    place: function (prefsHost, whereHost) {
      PREFS_HOST = prefsHost || PREFS_HOST; WHERE_HOST = whereHost || WHERE_HOST;
      var m = INST[''], p = m && m.partPrefs;
      if (PREFS_HOST && p && p.parentNode !== PREFS_HOST) PREFS_HOST.appendChild(p);
      mgPlaceWhere();
    },
    /* ACTION NEEDED panel (2026-12-07): splits the OPEN bench's own conversation area; right half shows the card/walkthrough. Also callable by hand: window.AmitCoderScreen.showAction({ ... }). */
    showAction: function (cfg) { var a = act(); if (a) a.show(cfg); },
    actCancel: function () { var a = act(); if (a) a.cancel(); },
    hideAction: function () { var a = act(); if (a) a.hide(); },
    actToggleWhy: function () { var a = act(); if (a) a.toggleWhy(); },
    actDoCopy: function () { var a = act(); if (a) a.doCopy(); },
    actStartWalk: function () { var a = act(); if (a) a.startWalk(); },
    actSetHelp: function (h) { var a = act(); if (a) a.setHelp(h); },
    actToggleFurther: function () { var a = act(); if (a) a.toggleFurther(); },
    actToggleRemind: function (i) { var a = act(); if (a) a.toggleRemind(i); },
    actToggleCheck: function (i) { var a = act(); if (a) a.toggleCheck(i); },
    actShowMe: function () { var a = act(); if (a) a.showMe(); },
    actShowMeLine: function (i) { var a = act(); if (a) a.showMeLine(i); },
    actNextStep: function () { var a = act(); if (a) a.nextStep(); }
  };
})();
