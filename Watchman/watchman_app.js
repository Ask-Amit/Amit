// Watchman, first working model. The pages live here; the frame is the Amit template.
// Rule of the app: a partner receives only what the person chose to send.
(function(){
'use strict';
const $=id=>document.getElementById(id);
const esc=s=>String(s==null?'':s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const KINDS={
  okay:{label:"I'm okay",send:'Today I am okay.'},
  struggling:{label:"I'm struggling",send:'I am struggling. Please pray with me, and ask me how I am.'},
  need:{label:'I need someone now',send:'I need someone now. Please call me.'},
  fell:{label:'I fell',send:'I fell, and I am telling you myself. Ask me tomorrow how I am doing.'}
};
const S={uid:null,plan:{},pairs:[],reqs:[],ready:false,error:''};

const css=`
.wm{padding:22px 28px;max-width:100%}
.wm h3{font-family:var(--amit-font-heading,'Cinzel',serif);color:var(--gold2);font-size:15px;margin:18px 0 8px}
.wm p{color:var(--text2);line-height:1.6;margin-bottom:10px}
.wm .dim{color:var(--muted);font-size:13px}
.wm label{display:block;color:var(--gold2);font-size:13px;margin:14px 0 4px}
.wm input,.wm textarea{width:100%;background:var(--amit-input-bg,rgba(255,255,255,.07));border:1px solid var(--border);border-radius:8px;padding:10px 12px;color:var(--text);font:inherit;font-size:15px}
.wm textarea{min-height:80px;resize:vertical}
.wm button,.wm a.wbtn{background:rgba(var(--amit-accent-rgb,201,168,76),.12);border:1px solid var(--gold);color:var(--gold2);border-radius:8px;padding:10px 16px;font:inherit;cursor:pointer;text-decoration:none;display:inline-block;margin:6px 8px 0 0}
.wm .big{display:flex;gap:14px;flex-wrap:wrap;margin:10px 0 18px}
.wm .big button{flex:1;min-width:210px;min-height:110px;font-size:22px;margin:0;border-width:2px}
.wm .b-okay{border-color:#3fae5f;color:#8ee6a6}
.wm .b-struggling{border-color:#d8a23a}
.wm .b-need{border-color:#e06a6a;color:#ffb0b0;background:rgba(224,106,106,.14)}
.wm .card{background:var(--card-head);border:1px solid var(--border);border-radius:12px;padding:16px 18px;margin-bottom:14px}
.wm .note{border-color:#d8a23a}
.wm .quote{font-size:18px;white-space:pre-wrap}
.wm a{color:var(--gold2)}
.wm .hero{background:var(--card-head);border:1px solid var(--border);border-radius:16px;padding:24px 26px;margin-bottom:16px}
.wm .hero h2{font-family:var(--amit-font-heading,'Cinzel',serif);color:var(--gold2);font-size:26px;margin-bottom:6px}
.wm .big button.b-need{flex-basis:100%;min-height:130px;font-size:28px}
.wm .big button.b-struggling,.wm .big button.b-okay{min-height:70px;font-size:18px}
.wm .chips button{border-radius:30px;padding:7px 14px;margin:0 6px 6px 0}
.wm .chips button.on{background:var(--gold);color:#17212a}
.wm .breath{width:130px;height:130px;margin:6px auto 10px;border-radius:50%;border:2px solid var(--gold);display:grid;place-items:center;text-align:center;color:var(--gold2);animation:wmbreathe 10s ease-in-out infinite}
@keyframes wmbreathe{0%,100%{transform:scale(.82)}40%{transform:scale(1.08)}50%{transform:scale(1.08)}}
.wm .week{display:flex;gap:8px;flex-wrap:wrap}
.wm .day{flex:1;min-width:52px;text-align:center;border:1px solid var(--border);border-radius:10px;padding:8px 2px;color:var(--muted);font-size:12px}
.wm .day.in{border-color:#3fae5f;color:#8ee6a6;background:rgba(63,174,95,.12)}
`;
document.head.appendChild(Object.assign(document.createElement('style'),{textContent:css}));

/* ---------- data ---------- */
const cacheKey=()=>'wat_plan_'+S.uid;
function myName(){ return (typeof getUserName==='function'&&getUserName())||(currentUser&&currentUser.email.split('@')[0])||'A friend'; }
const livePartners=()=>S.pairs.filter(p=>p.person_id===S.uid&&p.accepted_at&&!p.ended_at);

async function load(){
  const uid=currentUser?currentUser.id:null;
  if(uid!==S.uid){
    if(!uid&&S.uid)localStorage.removeItem('wat_plan_'+S.uid); // signing out clears this computer's copy
    S.uid=uid;S.plan={};S.pairs=[];S.reqs=[];
  }
  if(!uid||!db){S.ready=true;return;}
  try{S.plan=JSON.parse(localStorage.getItem(cacheKey())||'{}');}catch(e){S.plan={};}
  const [a,b,c]=await Promise.all([
    db.from('wat_plans').select('*').eq('user_id',uid).maybeSingle(),
    db.from('wat_pairs').select('*').order('created_at',{ascending:false}),
    db.from('wat_requests').select('*').order('created_at',{ascending:false}).limit(60)
  ]);
  const err=a.error||b.error||c.error;
  S.error=err?err.message:'';
  if(!a.error&&a.data){S.plan=a.data;localStorage.setItem(cacheKey(),JSON.stringify(a.data));}
  if(!b.error)S.pairs=b.data||[];
  if(!c.error)S.reqs=c.data||[];
  S.ready=true;
}

/* ---------- recording: kept only in this browser on this computer ---------- */
function idb(){return new Promise((ok,no)=>{const r=indexedDB.open('amit_watchman',1);r.onupgradeneeded=()=>r.result.createObjectStore('rec');r.onsuccess=()=>ok(r.result);r.onerror=()=>no(r.error);});}
async function recOp(mode,fn){const d=await idb();return new Promise((ok,no)=>{const t=d.transaction('rec',mode),r=fn(t.objectStore('rec'));t.oncomplete=()=>ok(r.result);t.onerror=()=>no(t.error);});}
const recKey=()=>S.uid||'signed-out';
const getRec=()=>recOp('readonly',s=>s.get(recKey())).catch(()=>null);
let recorder=null;
window.wmRecord=async function(){
  const btn=$('wm-rec');
  if(recorder){recorder.stop();return;}
  try{
    const stream=await navigator.mediaDevices.getUserMedia({audio:true});
    const parts=[];recorder=new MediaRecorder(stream);
    recorder.ondataavailable=e=>parts.push(e.data);
    recorder.onstop=async()=>{
      stream.getTracks().forEach(t=>t.stop());
      await recOp('readwrite',s=>s.put(new Blob(parts,{type:recorder.mimeType}),recKey()));
      recorder=null;btn.textContent='Record again';showRec('wm-rec-play');
    };
    recorder.start();btn.textContent='Stop recording';
  }catch(e){alert('The microphone could not be used: '+e.message);}
};
window.wmDeleteRec=async function(){if(!confirm('Delete your recording?'))return;await recOp('readwrite',s=>s.delete(recKey()));render();};
async function showRec(id){
  const el=$(id),b=await getRec();if(!el)return;
  el.innerHTML=b?`<audio controls src="${URL.createObjectURL(b)}"></audio>`:'<span class="dim">No recording yet.</span>';
}

/* ---------- the hard moment: shows at once, whatever else works or fails ---------- */
function crisisHtml(){
  return `<div class="card note"><b>If you or someone else is in danger:</b><br>
  <a class="wbtn" href="tel:988">Call 988</a><a class="wbtn" href="sms:988">Text 988</a><a class="wbtn" href="tel:911">Call 911</a>
  <div class="dim">988 is the US Suicide and Crisis Lifeline. Watchman is not an emergency service and nobody watches it around the clock.</div></div>`;
}
function hardMoment(kind,status){
  const p=S.plan||{},tel=String(p.contact_phone||'').replace(/[^\d+]/g,'');
  popupOpen(`<div class="wm" style="padding:0">
    <p id="wm-status">${esc(status)}</p>
    <p class="dim">In danger right now? <a href="tel:988">Call 988</a> · <a href="sms:988">Text 988</a> · <a href="tel:911">Call 911</a></p>
    <div class="breath">breathe<br>with me</div>
    <p style="text-align:center">Feet on the floor. In slowly, out slowly. Then change rooms or step outside.</p>
    ${p.my_words?`<h3>You said this when you were strong</h3><p class="quote">${esc(p.my_words)}</p>`:''}
    <div id="wm-hard-rec"></div>
    ${p.weak_hour?`<h3>Your plan for this moment</h3><p class="quote">${esc(p.weak_hour)}</p>`:''}
    ${p.verse?`<h3>Your words to hold on to</h3><p class="quote">${esc(p.verse)}</p>`:''}
    ${kind==='fell'?`<h3>The way back</h3><p class="quote">${esc(p.repair||'1. Stop where you are.\n2. Tell one person in your own words.\n3. Do one good thing.\n4. Set tomorrow’s limit.\nFalling is not the end. Telling it is how you get up.')}</p>`:''}
    ${tel?`<a class="wbtn" href="tel:${esc(tel)}">Call ${esc(p.contact_name||'my person')}</a><a class="wbtn" href="sms:${esc(tel)}">Text them</a>`:''}
    <button onclick="railAskAmit()">Talk with Amit</button>
    ${crisisHtml()}
  </div>`);
  getRec().then(b=>{const el=$('wm-hard-rec');if(el&&b)el.innerHTML=`<audio controls src="${URL.createObjectURL(b)}"></audio>`;});
}
let sending=false,feeling='';
const FEELINGS=['Tired','Lonely','Stressed','Angry','Bored','Tempted'];
window.wmFeel=function(f){feeling=feeling===f?'':f;document.querySelectorAll('.wm .chips button').forEach(b=>b.classList.toggle('on',b.textContent===feeling));};
window.wmPress=async function(kind,said){
  const note=$('wm-note'),text=((feeling?'Feeling '+feeling.toLowerCase()+'. ':'')+(said||(note&&note.value.trim())||KINDS[kind].send)).slice(0,1000);
  const shared=livePartners().length>0;
  const sentTo=livePartners().map(p=>p.partner_name||'your partner').join(' and ');
  if(kind!=='okay')hardMoment(kind,shared?'Telling '+sentTo+' now…':(S.uid?'You have no partner yet, so nobody else is told.':'You are not signed in, so nobody is told.'));
  if(!S.uid||!db){if(kind==='okay')alert('Sign in (right side) to keep this and to tell a partner.');return;}
  if(sending)return;sending=true;
  const {error}=await db.from('wat_requests').insert({kind,message:text,shared});
  sending=false;
  const msg=error?'This did NOT reach anyone: '+error.message+'. Call or text them yourself.'
    :shared?`Saved where ${sentTo} can see it. They see it when they open Watchman; it does not ring their phone, so call if you need them now.`
    :'Saved for you only. You have no partner yet.';
  const st=$('wm-status');if(st)st.textContent=msg;else alert(msg);
  if(!error){if(note)note.value='';feeling='';await load();render();}
};

/* ---------- pages ---------- */
const when=t=>new Date(t).toLocaleString('en-US',{month:'short',day:'numeric',hour:'numeric',minute:'2-digit'});
function needSignIn(){return `<div class="card note">Sign in with the lock on the right side to use this page.</div>`;}
function setupNote(){return S.error?`<div class="card note">The database is not ready or did not answer: ${esc(S.error)}</div>`:'';}

function weekStrip(mine){
  const days=new Set(mine.map(r=>new Date(r.created_at).toDateString()));
  let h='';
  for(let i=6;i>=0;i--){const d=new Date(Date.now()-i*864e5),on=days.has(d.toDateString());
    h+=`<div class="day${on?' in':''}">${d.toLocaleDateString('en-US',{weekday:'short'})}<br>${on?'✓':'·'}</div>`;}
  return `<h3>This week</h3><div class="week">${h}</div><p class="dim">The days you checked in. No streak to break.</p><p class="dim">${document.documentElement.dataset.watchmanExt==="on"?"Browser watch is on in this browser.":"Browser watch is not on in this browser."}</p>`;
}
function todayPage(){
  const mine=S.reqs.filter(r=>r.person_id===S.uid);
  const told=mine.filter(r=>r.kind!=='okay').length;
  const due=S.plan.review_date&&new Date(S.plan.review_date+'T00:00')<=new Date();
  return `${setupNote()}
  <div class="hero"><h2>You are more than the moment you are in.</h2>
  <p style="margin:0">Tell the truth first. Your partner hears what you send from here, and an automatic notice only if you turned that on.</p></div>
  <div class="chips"><span class="dim">What is it? (optional, goes with your message) </span>${FEELINGS.map(f=>`<button class="${f===feeling?'on':''}" onclick="wmFeel('${f}')">${f}</button>`).join('')}</div>
  <div class="big">${['need','struggling','okay'].map(k=>`<button class="b-${k}" onclick="wmPress('${k}')">${esc(KINDS[k].label)}</button>`).join('')}</div>
  <input id="wm-note" maxlength="1000" placeholder="Your own words, if you want (otherwise a short standard message is sent)">
  <button onclick="wmPress('fell')">I fell. Show me the way back</button>
  ${due?'<div class="card note">It is time to review your agreement with your partner (My plan).</div>':''}
  ${told?`<div class="card"><b>${told}</b> time${told===1?'':'s'} you told the truth when it was hard.</div>`:''}
  ${S.uid?weekStrip(mine):''}
  ${mine.length?'<h3>What you have sent</h3>':''}
  ${mine.slice(0,15).map(r=>`<div class="card"><div class="dim">${when(r.created_at)} · ${esc(KINDS[r.kind].label)}${r.shared?(r.seen_at?' · seen':' · not seen yet'):' · only you'}</div>
     <div>${esc(r.message)}</div>${r.reply?`<p style="margin-top:8px"><b>${esc(r.reply_name||'Partner')}:</b> ${esc(r.reply)}</p>`:''}
     <button onclick="wmRemove('${r.id}')">Delete</button></div>`).join('')}
  ${crisisHtml()}`;
}
window.wmRemove=async function(id){if(!confirm('Delete this from the record, for you and your partner?'))return;const {error}=await db.from('wat_requests').delete().eq('id',id);if(error)alert(error.message);await load();render();};

const FIELDS=[
  ['my_words','Write to yourself while you are strong: why you are doing this','textarea'],
  ['weak_hour','Your weak hour, and what you will do then ("If it is 11 at night and I am alone, I will…")','textarea'],
  ['verse','A Scripture or prayer you want in front of you (only if you want it)','textarea'],
  ['repair','If you fall: the steps back, in your own words','textarea'],
  ['contact_name','Who to call in a hard moment','text'],
  ['contact_phone','Their phone number','tel'],
  ['agreement','What you and your partner agreed: how you will help each other','textarea'],
  ['review_date','When you will look at that agreement again','date']
];
function planPage(){
  if(!S.uid)return needSignIn();
  return `${setupNote()}<p>Only you can read this page through the app. It is not yet encrypted, so whoever runs the database could read it.</p>
  <h3>What do you want to hear when you are stopped?</h3><p class="dim">Say it to yourself, in your own voice. It stays on this computer.</p>
  ${Object.keys(KIND_NAMES).map(k=>`<div class="card"><b>For ${KIND_NAMES[k]}</b><div id="wm-rp-${k}"></div><button id="wm-rk-${k}" onclick="wmRecordKind('${k}')">Record</button></div>`).join('')}
  <h3>Your own voice</h3><p class="dim">Record yourself while you are strong. It stays on this computer and is played back to you in a hard moment.</p>
  <div id="wm-rec-play"></div><button id="wm-rec" onclick="wmRecord()">Record</button><button onclick="wmDeleteRec()">Delete recording</button>
  <h3>In writing</h3>
  ${FIELDS.map(([k,l,t])=>`<label for="wm-${k}">${esc(l)}</label>`+(t==='textarea'
      ?`<textarea id="wm-${k}">${esc(S.plan[k]||'')}</textarea>`
      :`<input id="wm-${k}" type="${t}" value="${esc(S.plan[k]||'')}">`)).join('')}
  <p class="dim">Saved by itself as you type.</p><button onclick="wmSavePlan()">Save my plan</button> <span id="wm-saved" class="dim"></span>
`;
}
const saveTimers={};
async function saveField(k){
  const el=$('wm-'+k);if(!el||!S.uid||!db)return;
  const value=el.value.trim()||null;if((S.plan[k]||null)===value)return;
  const {error}=await db.from('wat_plans').upsert({user_id:S.uid,[k]:value,updated_at:new Date().toISOString()});
  const note=$('wm-saved');
  if(error){if(note)note.textContent='Not saved: '+error.message;return;}
  S.plan[k]=value;localStorage.setItem(cacheKey(),JSON.stringify(S.plan));if(note)note.textContent='Saved.';
}
['input','focusout'].forEach(type=>document.addEventListener(type,e=>{
  const k=e.target&&e.target.id&&e.target.id.slice(3);
  if(!k||!FIELDS.some(f=>f[0]===k))return;
  clearTimeout(saveTimers[k]);saveTimers[k]=setTimeout(()=>saveField(k),type==='input'?1500:0);
}));
window.wmSavePlan=async function(){
  const row={user_id:S.uid,updated_at:new Date().toISOString()};
  FIELDS.forEach(([k])=>row[k]=$('wm-'+k).value.trim()||null);
  const {error}=await db.from('wat_plans').upsert(row);
  if(error){$('wm-saved').textContent='Not saved: '+error.message;return;}
  S.plan=row;localStorage.setItem(cacheKey(),JSON.stringify(row));$('wm-saved').textContent='Saved.';
};

function partnerPage(){
  if(!S.uid)return needSignIn();
  const live=S.pairs.filter(p=>p.accepted_at&&!p.ended_at);
  const invites=S.pairs.filter(p=>p.person_id===S.uid&&!p.accepted_at&&!p.ended_at);
  const fromOthers=S.reqs.filter(r=>r.person_id!==S.uid);
  const nameOf=id=>(live.find(p=>p.person_id===id)||{}).person_name||'Your friend';
  return `${setupNote()}
  ${live.some(p=>p.partner_id===S.uid)?(document.documentElement.dataset.watchmanExt
    ?'<div class="card">Get a pop-up on this computer when they need you. <button onclick="wmAlertMe()">Alert me on this computer</button> <span id="wm-alerts" class="dim"></span></div>'
    :'<div class="card dim">To get a pop-up when they need you, add the Watchman browser extension on this computer.</div>'):''}
  <h3>Who walks with you</h3>
  ${livePartners().map(p=>`<div class="card">${esc(p.partner_name||'Partner')} <button onclick="wmEnd('${p.id}')">End now</button></div>`).join('')||'<p class="dim">No partner yet. You can still use Watchman with Amit only.</p>'}
  ${invites.map(p=>`<div class="card">Give this code to the person you trust: <b style="font-size:22px;letter-spacing:.1em">${esc(p.code)}</b><div class="dim">Good for 7 days, once.</div><button onclick="wmEnd('${p.id}')">Cancel</button></div>`).join('')}
  <button onclick="wmInvite()">Invite a partner</button>
  <h3>Walk with someone</h3>
  <input id="wm-code" maxlength="8" placeholder="Code they gave you" style="max-width:260px"> <button onclick="wmAccept()">Accept</button>
  ${live.filter(p=>p.partner_id===S.uid).map(p=>`<div class="card">You walk with ${esc(p.person_name||'your friend')} <button onclick="wmEnd('${p.id}')">Step back</button></div>`).join('')}
  ${live.some(p=>p.partner_id===S.uid)?`<div class="card note"><b>Before you answer</b><br>
    Thank them first: telling you took courage. Ask "How are you right now?" and listen.<br>
    Do not ask for details, do not lecture, do not say "again?".<br>
    If they may harm themselves or someone else, call them, and call 988 or 911.</div>`:''}
  ${fromOthers.length?'<h3>What they sent you</h3>':''}
  ${fromOthers.map(r=>`<div class="card"><div class="dim">${esc(nameOf(r.person_id))} · ${when(r.created_at)} · ${esc(KINDS[r.kind].label)}</div><div>${esc(r.message)}</div>
     ${r.reply?`<p class="dim">Answered: ${esc(r.reply)}</p>`:''}
     <input id="wm-re-${r.id}" maxlength="1000" placeholder="Answer them"><button onclick="wmReply('${r.id}')">Send</button>${r.seen_at?'':`<button onclick="wmReply('${r.id}',true)">Mark seen</button>`}</div>`).join('')}
  <p class="dim" style="margin-top:12px">This page checks for new messages every 30 seconds while it is open.</p>`;
}
window.wmAlertMe=async function(){
  const {data,error}=await db.rpc('wat_device_add');
  if(error){$('wm-alerts').textContent='Not set up: '+error.message;return;}
  window.postMessage({watchmanAlertKey:data},location.origin);
};
window.addEventListener('message',e=>{if(e.source===window&&e.data&&e.data.watchmanAlertsOn&&$('wm-alerts'))$('wm-alerts').textContent='On. A notice will pop up when they need you.';});
window.addEventListener('load',()=>{if(location.hash==='#partner'){history.replaceState(null,'',location.pathname);setTimeout(()=>openPage(3),600);}});
window.wmInvite=async function(){const {error}=await db.from('wat_pairs').insert({person_name:myName()});if(error)alert(error.message);await load();render();};
window.wmAccept=async function(){const code=$('wm-code').value.trim();if(!code)return;const {data,error}=await db.rpc('wat_accept',{p_code:code,p_name:myName()});alert(error?error.message:'You now walk with '+data+'.');await load();render();};
window.wmEnd=async function(id){if(!confirm('End this now? They will no longer see anything.'))return;const {error}=await db.rpc('wat_end',{p_pair:id});if(error)alert(error.message);await load();render();};
window.wmReply=async function(id,seenOnly){
  const text=seenOnly?'':$('wm-re-'+id).value.trim();if(!seenOnly&&!text)return;
  const {error}=await db.rpc('wat_reply',{p_request:id,p_reply:text,p_name:myName()});
  if(error)alert(error.message);await load();render();
};

window.wmSetupWatch=async function(){
  const m=$('wm-setup');m.textContent='Asking the Amit Helper…';
  try{const r=await fetch('http://localhost:8710/api/watchman/setup',{signal:AbortSignal.timeout(8000)});const j=await r.json();
    m.textContent=j.ok?'A window with the steps will open in a few seconds.':'The Helper could not do it: '+(j.error||r.status)+'. Update your Helper and try again.';
  }catch(err){m.textContent='The Amit Helper did not answer. Install or update it first (Hub, Help), and allow this page to reach your computer if the browser asks.';}
};
const aboutPage=()=>`<div class="hero"><h2>Someone to walk with you, not to watch you</h2>
<p style="margin:0">A watchman stays awake because he cares what happens to the people inside the walls (Ezekiel 33). This is here to help you and encourage you, never to catch you.</p></div>
<h3>Why it is here</h3>
<p>Most of us are weakest when we are alone, tired or hurting, and shame tells us to hide it. You are not the only one. Watchman gives you a way to be strong ahead of time, and to have help when you are not.</p>
<h3>What it does</h3>
<p>While you are strong, you record what you want to hear. When a hard moment comes, one press reaches the person you chose. If you turn on the browser watch and it stops a page, you hear your own voice, you get a prayer and one next step, and Amit can come and sit with you.</p>
<h3>You are in charge of it</h3>
<p>Nothing is hidden. You turn it on, you choose your partner, and you decide whether they are told automatically. You can always see what was sent. Once you lock it with two codes, loosening it takes both of you and two hours, because you asked for that while you were strong.</p>
<h3>What it does not do</h3>
<p>It keeps no record of the pages you read. It checks only the names of sites, with Cloudflare's family filter and your own list. It will miss things, it does not cover your phone, your browser's own switch can still turn it off, and it is not an emergency service.</p>
<h3>Your privacy</h3>
<p>Your plan and messages are stored under your sign-in and are not yet encrypted. Your recording stays on this computer. Talking with Amit is processed by Claude.</p>
<div class="card"><b>Turn on the browser watch on this computer</b><p class="dim">It comes with the Amit Helper. This downloads the extension and shows you the steps.</p><button onclick="wmSetupWatch()">Turn on Watchman on this computer</button> <span id="wm-setup" class="dim"></span></div>
<p>If you have fallen before, you are still welcome here. Falling is not the end, and telling is how you get up.</p>
<p>"Confess your faults one to another, and pray one for another." (James 5:16)</p>${crisisHtml()}`;

window.WM_PAGES=[
  {id:1,icon:'🕯️',name:'Today',sub:'Tell the truth',html:todayPage},
  {id:2,icon:'📝',name:'My plan',sub:'Written while strong',html:planPage},
  {id:3,icon:'🤝',name:'Partner',sub:'Who walks with you',html:partnerPage},
  {id:4,icon:'🧭',name:'About',sub:'Why, and turn it on',html:aboutPage}
];
function render(){
  // never wipe something half typed
  const a=document.activeElement;
  if(a&&a.closest&&a.closest('.wm')&&/INPUT|TEXTAREA/.test(a.tagName)&&a.value)return;
  WM_PAGES.forEach(p=>{const el=$('wm-page-'+p.id);if(el)el.innerHTML=p.html();});
  if($('wm-rec-play')){showRec('wm-rec-play');Object.keys(KIND_NAMES).forEach(showKindRec);}
}
window.wmRender=async function(){render();await load();render();};
// arriving from the browser watch: show the choice. Nothing is sent without a press here.
window.addEventListener("load",()=>{
  const want=(location.hash.match(/^#do=(noticed|need)$/)||[])[1];if(!want)return;
  history.replaceState(null,"",location.pathname);
  setTimeout(()=>popupOpen(`<div class="wm" style="padding:0"><h3>${want==="need"?"I am here.":"Thank you for stopping."}</h3>
    <p>${want==="need"?"Press to tell your partner and see your own plan.":"Press to tell your partner that Watchman stopped an adult or listed site. The site name is not sent."}</p>
    <button onclick="wmFromWatch('${want}')">${want==="need"?"I need someone now":"Tell my partner"}</button>
    <button onclick="popupClose()">Not now</button>${crisisHtml()}</div>`),1500);
});
const STOP={
  adult:{head:'I know you may be tempted right now.',verse:'"God is faithful... with the temptation he will also make the way of escape." (1 Corinthians 10:13)',
    pray:['Father, You see me right now, and You have not turned away. Show me the way out You promised, and give me the strength to take it.','Make my eyes and my heart clean, and help me love what is good. In Yeshua\'s name, amen.'],
    next:['Stand up and leave the device where it is.','Go where other people are, or step outside.','Call or text the person who walks with you.']},
  selfharm:{head:'I am glad you are still here.',verse:'"The Lord is near to the brokenhearted." (Psalm 34:18)',
    pray:['Father, this hurts, and You are near. Hold me through this hour.','Send someone to me, and give me courage to let them help. In Yeshua\'s name, amen.'],
    next:['Call or text 988 now. You do not have to be sure it is bad enough.','Put anything you could hurt yourself with out of reach.','Go and be near someone, and tell them plainly that you are not okay.']},
  other:{head:'You asked me to stop you here.',verse:'"God is faithful... with the temptation he will also make the way of escape." (1 Corinthians 10:13)',
    pray:['Father, I asked for help because I know this is not good for me. Help me keep my word today. In Yeshua\'s name, amen.'],
    next:['Close this and do the next right thing.','Tell someone what was pulling at you.']}
};
const KIND_NAMES={adult:'adult sites',selfharm:'self-harm sites',other:'other sites on my list'};
// recordings made for one kind of page, kept in this browser
const getRecFor=k=>recOp('readonly',o=>o.get(recKey()+':'+k)).catch(()=>null).then(b=>b||getRec());
let kindRec=null;
window.wmRecordKind=async function(k){
  const btn=$('wm-rk-'+k);
  if(kindRec){kindRec.stop();return;}
  try{
    const stream=await navigator.mediaDevices.getUserMedia({audio:true}),parts=[];
    kindRec=new MediaRecorder(stream);recorder=kindRec;
    kindRec.ondataavailable=e=>parts.push(e.data);
    kindRec.onstop=async()=>{stream.getTracks().forEach(t=>t.stop());await recOp('readwrite',o=>o.put(new Blob(parts,{type:kindRec.mimeType}),recKey()+':'+k));
      kindRec=null;recorder=null;btn.textContent='Record again';showKindRec(k);};
    kindRec.start();btn.textContent='Stop recording';
  }catch(e){alert('The microphone could not be used: '+e.message);}
};
async function showKindRec(k){
  const el=$('wm-rp-'+k),b=await recOp('readonly',o=>o.get(recKey()+':'+k)).catch(()=>null);
  if(el)el.innerHTML=b?`<audio controls src="${URL.createObjectURL(b)}"></audio>`:'<span class="dim">Nothing recorded yet.</span>';
}

// Stopped by the browser watch: their own words first.
// Amit steps in: the person's own private Ask Amit chat, told what just happened
const HELP_NOTE={
  adult:'Watchman just stopped me. I need help now.',
  selfharm:'Watchman just stopped me at a self-harm page. I am not okay and I need help now.',
  other:'Watchman just stopped me. I could use help.'
};
let amitBusy=false,amitAt=0,toldPartner=false;
// stop times, kept in this browser only, so Amit knows how to care (he never says the number)
const stopsKey=()=>'wat_stops_'+S.uid;
function noteStop(){
  const week=Date.now()-7*864e5,a=JSON.parse(localStorage.getItem(stopsKey())||'[]').filter(t=>t>week);
  a.push(Date.now());localStorage.setItem(stopsKey(),JSON.stringify(a.slice(-50)));
}
// the private packet: sent with the request to Amit, never shown in the chat. Never an address or anything about the page.
function packet(kind){
  const p=S.plan||{},n=JSON.parse(localStorage.getItem(stopsKey())||'[]').length;
  const head=['WATCHMAN MOMENT',kind,new Date().toLocaleTimeString('en-US',{hour:'numeric',minute:'2-digit'}),'stops7d='+n,
    'partnerTold='+(toldPartner?'yes':'no'),p.contact_name?'trusted='+String(p.contact_name).slice(0,40):''].filter(Boolean).join(' | ');
  return (head+(p.my_words?' | theirWords: '+p.my_words:'')+(p.weak_hour?' | theirPlan: '+p.weak_hour:'')).replace(/\s+/g,' ').slice(0,500);
}
function shownLine(kind){
  const p=S.plan||{},n=JSON.parse(localStorage.getItem(stopsKey())||'[]').length;
  const what={adult:'an adult page',selfharm:'a self-harm page',other:'a page on my list'}[kind]||'a page';
  return ['From Watchman (automatic): stopped '+what+' at '+new Date().toLocaleTimeString('en-US',{hour:'numeric',minute:'2-digit'}),
    n?(n===1?'first time this week':n+' times this week'):'',
    toldPartner?'my partner was told':'my partner was not told',
    p.contact_name?'my trusted person: '+p.contact_name:'',
    p.my_words?'my words to myself: '+p.my_words:'',
    p.weak_hour?'my plan: '+p.weak_hour:''].filter(Boolean).join('\n').slice(0,1500);
}
// a check-back the person asks for; it works while this page stays open
function offerCheck(){
  if($('wm-check'))return;
  const b=Object.assign(document.createElement('button'),{id:'wm-check',textContent:'Check on me in 10 minutes'});
  b.style.cssText='position:fixed;left:50%;transform:translateX(-50%);bottom:18px;z-index:9997;background:var(--card-head);color:var(--gold2);border:1px solid var(--gold);border-radius:30px;padding:10px 20px;font:inherit;cursor:pointer';
  b.onclick=()=>{b.textContent='I will check on you. Keep this page open.';b.disabled=true;
    setTimeout(async()=>{b.remove();try{const id=AmitChat.helpId,say='It has been ten minutes. Please check on me.';
      await AmitChat.openHelp();await AmitChat.source.send(AmitChat.helpId,say);
      await AmitChat.source.ask(AmitChat.helpId,{app:'watchman',place:{page:'watchman',label:'Watchman'},note:'WATCHMAN CHECK-BACK they asked for'});AmitChat.showHelpChat();}
      catch(e){alert('Amit could not check back: '+e.message);}},6e5);};
  document.body.appendChild(b);
}
window.wmAmit=async function(kind){
  if(amitBusy)return;
  if(!S.uid){popupClose();railAskAmit();return;}
  amitBusy=true;
  try{
    for(let n=0;n<32&&!(window.AmitChat&&AmitChat.live);n++){
      if(n===4&&window.AmitMaster){AmitMaster.ask();}          // loads the chat if it is not there yet
      await new Promise(r=>setTimeout(r,250));
    }
    if(!(window.AmitChat&&AmitChat.live))throw new Error('the chat did not load');
    popupClose();
    if(!await AmitChat.openHelp())throw new Error('the private chat did not open');
    if(Date.now()-amitAt>6e5){
      const say=HELP_NOTE[kind]||HELP_NOTE.other,id=AmitChat.helpId;
      await AmitChat.source.send(id,shownLine(kind));
      await AmitChat.source.send(id,say);
      await AmitChat.source.ask(id,{app:'watchman',place:{page:'watchman',label:'Watchman'},note:packet(kind)});
      offerCheck();
      amitAt=Date.now();AmitChat.showHelpChat();
    }
  }catch(e){alert('Amit could not be brought in: '+e.message+'. Call or text your person, or 988.');}
  amitBusy=false;
};
// Amit comes on his own: after the recording, or after a short count if there is nothing to play
let joinTimer=null;
function joinSoon(kind,seconds){
  clearInterval(joinTimer);
  const el=$('wm-join');if(!el||!S.uid)return;
  let left=seconds;
  const show=()=>{el.innerHTML='Amit is joining you in '+left+' seconds. <button onclick="wmStay()">Not yet, let me stay here</button>';};
  show();
  joinTimer=setInterval(()=>{
    const now=$('wm-join');
    if(!now||!now.offsetParent){clearInterval(joinTimer);return;}       // the box was closed
    if(--left>0){show();return;}
    clearInterval(joinTimer);wmAmit(kind);
  },1000);
}
window.wmStay=function(){clearInterval(joinTimer);const el=$('wm-join');if(el)el.textContent='Take your time. Press "Talk with Amit now" when you are ready.';};
function stoppedScreen(kind,told){
  const p=S.plan||{},k=STOP[kind]||STOP.other;
  popupOpen(`<div class="wm" style="padding:0">
    <h3>${esc(k.head)}</h3>
    ${kind==='selfharm'?crisisHtml():''}
    <p>You asked to be held accountable, so here I am. ${esc(told)} This is your chance to think again.</p>
    <p>${esc(k.verse)}</p>
    <ul style="margin:0 0 10px 20px;line-height:1.8">${k.next.map(n=>`<li>${esc(n)}</li>`).join('')}</ul>
    ${p.my_words?`<h3>You said this when you were strong</h3><p class="quote">${esc(p.my_words)}</p>`:''}
    <div id="wm-stop-rec"></div>
    ${p.weak_hour?`<h3>Your plan for this moment</h3><p class="quote">${esc(p.weak_hour)}</p>`:''}
    ${p.verse?`<h3>Your words to hold on to</h3><p class="quote">${esc(p.verse)}</p>`:''}
    <div id="wm-pray" hidden class="card">${k.pray.map(x=>`<p>${esc(x)}</p>`).join('')}</div>
    <button onclick="document.getElementById('wm-pray').hidden=false">Pray with me</button>
    <button onclick="popupClose()">I am walking away</button>
    <button onclick="wmFromWatch('noticed')">Tell my partner</button>
    <button onclick="wmFromWatch('need')">I need someone now</button>
    <div id="wm-join" class="card"></div>
    <button onclick="wmAmit('${kind}')">Talk with Amit now</button>
    <p class="dim">${S.uid?'When your recording finishes, Amit joins you in your private chat. Others using the app cannot see it; it is not encrypted.':'Sign in to have Amit join you in a private chat.'}</p>
    ${crisisHtml()}
  </div>`);
  joinSoon(kind,20);
  getRecFor(kind).then(b=>{
    const el=$('wm-stop-rec');
    if(!b)return;
    if(!el)return;
    el.innerHTML=`<audio controls autoplay src="${URL.createObjectURL(b)}"></audio>`;
    const au=el.querySelector('audio');
    au.onended=()=>{if(au.isConnected&&au.offsetParent&&S.uid)wmAmit(kind);};
    // browsers may hold sound back until a press; then offer one big button
    au.onplay=()=>{clearInterval(joinTimer);const j=$('wm-join');if(j)j.textContent='Amit will join you when your recording ends.';};
    au.play().catch(()=>{joinSoon(kind,30);const btn=document.createElement('button');btn.textContent='▶ Hear your own words';btn.style.fontSize='20px';
      btn.onclick=()=>{au.play();btn.remove();};el.prepend(btn);});
    // stop the voice when the box is closed
    const watch=setInterval(()=>{if(!au.isConnected||!au.offsetParent){au.pause();clearInterval(watch);}},500);
  });
}
// sends the agreed notice; never more than once in ten minutes
async function autoTell(kind){
  if(!S.uid||!db)return 'You are not signed in, so your partner could NOT be told.';
  if(!livePartners().length)return 'You have no partner yet, so nobody was told.';
  const key='wat_told_'+S.uid+kind;
  if(Date.now()-Number(localStorage.getItem(key)||0)<6e5)return 'Your partner was told a few minutes ago.';
  const what=kind==='selfharm'?'a self-harm page. Please reach out to me now':kind==='adult'?'an adult page. Please ask me how I am':'a page on my list. Please ask me how I am';
  const {error}=await db.from('wat_requests').insert({kind:kind==='selfharm'?'need':'struggling',message:'Automatic notice: Watchman stopped '+what+'.',shared:true});
  if(error)return 'The notice to your partner did NOT go: '+error.message;
  localStorage.setItem(key,String(Date.now()));
  return 'As you agreed, your partner has been told.';
}
// someone asked to loosen the watch: the partner is told
async function onLoosen(){
  const m=location.hash.match(/^#loosen=(off|quiet|remove|allow)$/);if(!m)return;
  history.replaceState(null,"",location.pathname);
  if(!document.documentElement.dataset.watchmanExt)return;
  const what={off:'switch Watchman off',quiet:'stop the automatic notices',remove:'take a site off my list',allow:'let a stopped site through'}[m[1]];
  let n=0;const t=setInterval(async()=>{if(!(currentUser||++n>12))return;clearInterval(t);await load();
    if(!S.uid||!livePartners().length)return;
    const {error}=await db.from('wat_requests').insert({kind:'struggling',message:'Automatic notice: I asked to '+what+'. It takes effect in 2 hours. Please check on me.',shared:true});
    popupOpen(`<div class="wm" style="padding:0"><h3>${error?'Your partner could NOT be told.':'Your partner has been told.'}</h3><p>You have two hours to think again. You can cancel on the Watchman setup page. You are more than this moment.</p></div>`);},250);
}
window.addEventListener("load",onLoosen);
window.addEventListener("hashchange",onLoosen);
function onStopped(){
  const m=location.hash.match(/^#stopped=(adult|selfharm|other)(&tell=1)?$/);
  if(!m){if(location.hash==='#setup'){history.replaceState(null,"",location.pathname);openPage(2);}return;}
  history.replaceState(null,"",location.pathname);
  // give sign-in a moment so the person's own plan is on the screen
  let n=0;const t=setInterval(async()=>{if(!(currentUser||++n>12))return;clearInterval(t);await load();
    // automatic notice only when the watch is really running in this browser
    if(S.uid)noteStop();
    const told=m[2]&&document.documentElement.dataset.watchmanExt?await autoTell(m[1]):'Nobody has been told.';
    toldPartner=/has been told|was told a few/.test(told);
    stoppedScreen(m[1],told);},250);
}
window.addEventListener("load",onStopped);
window.addEventListener("hashchange",onStopped);
window.wmFromWatch=function(want){
  popupClose();
  wmPress(want==="need"?"need":"struggling",want==="need"?undefined:"Watchman stopped a site I am trying to stay away from, and I am telling you. Please ask me how I am.");
};
setInterval(async()=>{
  const p=$('detail-3');
  if(S.uid&&!document.hidden&&p&&p.classList.contains('active')&&!recorder){await load();render();}
},30000);
})();
