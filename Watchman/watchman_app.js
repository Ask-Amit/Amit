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
window.wmPress=async function(kind){
  const note=$('wm-note'),text=((feeling?'Feeling '+feeling.toLowerCase()+'. ':'')+((note&&note.value.trim())||KINDS[kind].send)).slice(0,1000);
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
  return `<h3>This week</h3><div class="week">${h}</div><p class="dim">The days you checked in. No streak to break.</p>`;
}
function todayPage(){
  const mine=S.reqs.filter(r=>r.person_id===S.uid);
  const told=mine.filter(r=>r.kind!=='okay').length;
  const due=S.plan.review_date&&new Date(S.plan.review_date+'T00:00')<=new Date();
  return `${setupNote()}
  <div class="hero"><h2>You are more than the moment you are in.</h2>
  <p style="margin:0">Tell the truth first. Your partner hears only what you send from here.</p></div>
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
  ['my_words','Say it to yourself while you are strong: why you are doing this','textarea'],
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
  ${FIELDS.map(([k,l,t])=>`<label for="wm-${k}">${esc(l)}</label>`+(t==='textarea'
      ?`<textarea id="wm-${k}">${esc(S.plan[k]||'')}</textarea>`
      :`<input id="wm-${k}" type="${t}" value="${esc(S.plan[k]||'')}">`)).join('')}
  <button onclick="wmSavePlan()">Save my plan</button> <span id="wm-saved" class="dim"></span>
  <h3>Your own voice</h3><p class="dim">Record yourself while you are strong. It stays on this computer and is played back to you in a hard moment.</p>
  <div id="wm-rec-play"></div><button id="wm-rec" onclick="wmRecord()">Record</button><button onclick="wmDeleteRec()">Delete recording</button>`;
}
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
window.wmInvite=async function(){const {error}=await db.from('wat_pairs').insert({person_name:myName()});if(error)alert(error.message);await load();render();};
window.wmAccept=async function(){const code=$('wm-code').value.trim();if(!code)return;const {data,error}=await db.rpc('wat_accept',{p_code:code,p_name:myName()});alert(error?error.message:'You now walk with '+data+'.');await load();render();};
window.wmEnd=async function(id){if(!confirm('End this now? They will no longer see anything.'))return;const {error}=await db.rpc('wat_end',{p_pair:id});if(error)alert(error.message);await load();render();};
window.wmReply=async function(id,seenOnly){
  const text=seenOnly?'':$('wm-re-'+id).value.trim();if(!seenOnly&&!text)return;
  const {error}=await db.rpc('wat_reply',{p_request:id,p_reply:text,p_name:myName()});
  if(error)alert(error.message);await load();render();
};

const aboutPage=()=>`<p>A watchman warns because he cares what happens to people (Ezekiel 33).</p>
<p><b>What this first version does:</b> you write your own plan while strong, you tell the truth with one press, and a partner you chose hears only what you sent.</p>
<p><b>What it does not do:</b> it does not watch websites, block anything, record what you do, ring your partner's phone, or act as an emergency service.</p>
<p><b>Privacy:</b> what you send and your plan are stored under your sign-in and are not yet encrypted. Your recording stays on this computer. Talking with Amit is processed by Claude.</p>
<p>"Confess your faults one to another, and pray one for another." (James 5:16)</p>${crisisHtml()}`;

window.WM_PAGES=[
  {id:1,icon:'🕯️',name:'Today',sub:'Tell the truth',html:todayPage},
  {id:2,icon:'📝',name:'My plan',sub:'Written while strong',html:planPage},
  {id:3,icon:'🤝',name:'Partner',sub:'Who walks with you',html:partnerPage},
  {id:4,icon:'🧭',name:'About',sub:'What it does',html:aboutPage}
];
function render(){
  // never wipe something half typed
  const a=document.activeElement;
  if(a&&a.closest&&a.closest('.wm')&&/INPUT|TEXTAREA/.test(a.tagName)&&a.value)return;
  WM_PAGES.forEach(p=>{const el=$('wm-page-'+p.id);if(el)el.innerHTML=p.html();});
  if($('wm-rec-play'))showRec('wm-rec-play');
}
window.wmRender=async function(){render();await load();render();};
setInterval(async()=>{
  const p=$('detail-3');
  if(S.uid&&!document.hidden&&p&&p.classList.contains('active')&&!recorder){await load();render();}
},30000);
})();
