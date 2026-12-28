const $ = id => document.getElementById(id);
const get = () => chrome.storage.local.get(['mine', 'allowed', 'last', 'on', 'tell', 'lock', 'fails', 'until']);
const set = o => chrome.storage.local.set(o);
const say = t => { $('msg').textContent = t; };

async function hash(salt, code) {
  const key = await crypto.subtle.importKey('raw', new TextEncoder().encode(code), 'PBKDF2', false, ['deriveBits']);
  const bits = await crypto.subtle.deriveBits({ name: 'PBKDF2', salt: new TextEncoder().encode(salt), iterations: 200000, hash: 'SHA-256' }, key, 256);
  return Array.from(new Uint8Array(bits), b => b.toString(16).padStart(2, '0')).join('');
}

// true when no lock exists yet, or when both codes are right
async function both() {
  const { lock, fails = 0, until = 0 } = await get();
  if (!lock) return true;
  if (Date.now() < until) { say('Too many wrong tries. Wait ten minutes.'); return false; }
  const ok = (await hash(lock.salt, $('u1').value)) === lock.a && (await hash(lock.salt, $('u2').value)) === lock.b;
  $('u1').value = $('u2').value = '';
  if (ok) { await set({ fails: 0 }); say(''); return true; }
  const n = fails + 1;
  await set(n >= 5 ? { fails: 0, until: Date.now() + 6e5 } : { fails: n });
  say('Both codes are needed, and they must be right.');
  return false;
}

// anything that loosens the watch waits two hours; this carries out what is due
async function applyDue() {
  const { pending = [], mine = [], allowed = [] } = await chrome.storage.local.get(['pending', 'mine', 'allowed']);
  const due = pending.filter(p => Date.now() >= p.at);
  if (!due.length) return;
  const out = { pending: pending.filter(p => Date.now() < p.at) };
  let m = mine, a = allowed;
  for (const p of due) {
    if (p.type === 'off') out.on = false;
    if (p.type === 'quiet') out.tell = false;
    if (p.type === 'remove') m = m.filter(x => (x.d || x) !== p.site);
    if (p.type === 'allow') a = [...new Set([...a, p.site])];
  }
  await chrome.storage.local.set({ ...out, mine: m, allowed: a });
}

const WAIT = 2 * 60 * 60 * 1000;
const WHAT = { off: 'Watching switches OFF', quiet: 'Automatic notice switches OFF', remove: 'Removed from your list', allow: 'Let through' };
async function later(type, site) {
  const { pending = [] } = await get();
  if (pending.some(p => p.type === type && p.site === site)) return say('That is already waiting.');
  await set({ pending: [...pending, { type, site, at: Date.now() + WAIT }] });
  say('It takes effect in 2 hours. You can cancel any time before then.');
  draw();
  window.open('https://askamit.org/Watchman/Watchman.html#loosen=' + type, '_blank');   // your partner is told
}

async function draw() {
  await applyDue();
  const { pending = [] } = await get();
  $('waiting').textContent = '';
  pending.forEach((p, i) => {
    const li = document.createElement('li'), b = document.createElement('button');
    li.textContent = WHAT[p.type] + (p.site ? ' (' + p.site + ')' : '') + ' at ' + new Date(p.at).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }) + ' ';
    b.textContent = 'Cancel';
    b.onclick = async () => { await set({ pending: pending.filter((x, j) => j !== i) }); say('Cancelled. Well done.'); draw(); };
    li.appendChild(b); $('waiting').appendChild(li);
  });
  const { mine = [], last, on = true, tell = false, lock } = await get();
  $('make').hidden = !!lock; $('use').hidden = !lock;
  $('lockstate').textContent = lock ? 'Locked.' : 'Not locked yet.';
  $('state').textContent = on ? 'ON' : 'OFF'; $('toggle').textContent = on ? 'Switch off' : 'Switch on';
  $('tellstate').textContent = tell ? 'ON' : 'OFF'; $('tell').textContent = tell ? 'Turn off' : 'Turn on';
  $('list').textContent = '';
  mine.forEach((m, i) => {
    const li = document.createElement('li'), b = document.createElement('button');
    li.textContent = (m.d || m) + ' (' + (m.k || 'other') + ') '; b.textContent = 'Remove';
    b.onclick = async () => { if (await both()) later('remove', m.d || m); };
    li.appendChild(b); $('list').appendChild(li);
  });
  $('wrong').hidden = !last; $('wrongsite').textContent = last || '';
}

$('lock').onclick = async () => {
  const a = $('c1').value, b = $('c2').value;
  if (a.length < 4 || b.length < 4) return say('Each code needs at least 4 characters.');
  if (a === b) return say('The two codes must be different.');
  const salt = crypto.randomUUID();
  await set({ lock: { salt, a: await hash(salt, a), b: await hash(salt, b) } });
  $('c1').value = $('c2').value = ''; say('Locked. Both codes are now needed to switch off.'); draw();
};
// switching on is always free; switching off needs both
$('toggle').onclick = async () => { const { on = true } = await get(); if (!on) { await set({ on: true }); draw(); } else if (await both()) later('off'); };
$('tell').onclick = async () => { const { tell = false } = await get(); if (!tell) { await set({ tell: true }); draw(); } else if (await both()) later('quiet'); };
$('add').onclick = async () => {
  const d = $('site').value.trim().toLowerCase().replace(/^https?:\/\//, '').replace(/^www\./, '').split('/')[0];
  if (!d.includes('.')) return;
  const { mine = [] } = await get();
  if (!mine.some(m => (m.d || m) === d)) await set({ mine: [...mine, { d, k: $('kind').value }] });
  $('site').value = ''; draw();
};
$('allow').onclick = async () => {
  const { last, allowed = [] } = await get();
  if (last && await both()) later('allow', last);
};
draw();
