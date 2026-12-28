// Watchman browser watch. It keeps no history. It sends nothing itself:
// a stopped page opens the person's own Watchman page with only the KIND of site.
const cache = new Map();
const OWN = ['askamit.org', 'cloudflare-dns.com'];
const under = (host, d) => host === d || host.endsWith('.' + d);

async function blocked(server, host) {
  const r = await fetch(`https://${server}.cloudflare-dns.com/dns-query?name=${encodeURIComponent(host)}&type=A`,
    { headers: { accept: 'application/dns-json' }, signal: AbortSignal.timeout(4000) });
  const j = await r.json();
  return (j.Answer || []).some(a => a.data === '0.0.0.0');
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

// returns null (fine), 'adult', 'selfharm', 'other' or 'harmful' (dangerous to the computer)
async function judge(host) {
  await applyDue();
  const { mine = [], allowed = [], on = true } = await chrome.storage.local.get(['mine', 'allowed', 'on']);
  if (!on || OWN.some(d => under(host, d))) return null;
  const listed = mine.map(m => typeof m === 'string' ? { d: m, k: 'other' } : m).find(m => under(host, m.d));
  if (listed) return listed.k;
  if (allowed.includes(host)) return null;
  if (cache.has(host)) return cache.get(host);
  let kind = null;
  try {
    if (await blocked('family', host)) kind = (await blocked('security', host)) ? 'harmful' : 'adult';
  } catch (e) { return null; }           // no answer: let the page through, never break browsing
  if (cache.size > 2000) cache.clear();
  cache.set(host, kind);
  return kind;
}

const isName = h => h.includes('.') && !/^[\d.]+$/.test(h) && !h.startsWith('[') && !h.endsWith('.local');

chrome.webNavigation.onBeforeNavigate.addListener(async d => {
  if (d.frameId !== 0) return;
  let u; try { u = new URL(d.url); } catch (e) { return; }
  if (!/^https?:$/.test(u.protocol) || !isName(u.hostname)) return;
  const kind = await judge(u.hostname);
  if (!kind) return;
  if (kind === 'harmful') { chrome.tabs.update(d.tabId, { url: chrome.runtime.getURL('notice.html?k=harmful') }); return; }
  await chrome.storage.local.set({ last: u.hostname });          // stays on this computer, for mistakes
  const { tell = false } = await chrome.storage.local.get('tell');
  chrome.tabs.update(d.tabId, { url: `https://askamit.org/Watchman/Watchman.html#stopped=${kind}${tell ? '&tell=1' : ''}` });
});

// first install: open setup
chrome.runtime.onInstalled.addListener(i => { if (i.reason === 'install') chrome.runtime.openOptionsPage(); });

// --- Alerts for a partner: ask once a minute who needs me, and show a Windows notice ---
const DB = 'https://hleqtjqojksurvkyqixt.supabase.co/rest/v1/rpc/wat_alerts';
const PUBLIC_KEY = 'sb_publishable_0pptfPselXI0V9JmnhXgbA_dAGurCiF';
const TITLE = { need: 'Your accountability partner needs help right now', struggling: 'Your accountability partner is struggling', fell: 'Your accountability partner fell and is telling you' };
async function checkAlerts() {
  const { alertToken, shown = [] } = await chrome.storage.local.get(['alertToken', 'shown']);
  if (!alertToken) return;
  let rows;
  try {
    const r = await fetch(DB, { method: 'POST', headers: { apikey: PUBLIC_KEY, 'Content-Type': 'application/json' }, body: JSON.stringify({ p_token: alertToken }), signal: AbortSignal.timeout(8000) });
    if (!r.ok) return;
    rows = await r.json();
  } catch (e) { return; }
  const fresh = rows.filter(a => !shown.includes(a.id));
  if (!fresh.length) return;
  // one notice per person, the most urgent first; never anything about a site
  const best = {};
  for (const a of fresh) if (!best[a.who] || a.kind === 'need') best[a.who] = a;
  for (const a of Object.values(best)) {
    chrome.notifications.create('wat-' + a.id, { type: 'basic', iconUrl: 'icon.png', title: TITLE[a.kind] || TITLE.struggling,
      message: 'From ' + a.who + '. Click to open Watchman and answer.', priority: 2, requireInteraction: a.kind === 'need' });
  }
  await chrome.storage.local.set({ shown: [...shown, ...fresh.map(a => a.id)].slice(-200) });
}
chrome.alarms.create('alerts', { periodInMinutes: 1 });
chrome.alarms.onAlarm.addListener(a => { if (a.name === 'alerts') checkAlerts(); });
chrome.runtime.onStartup.addListener(checkAlerts);
chrome.storage.onChanged.addListener(c => { if (c.alertToken) checkAlerts(); });
chrome.notifications.onClicked.addListener(id => {
  chrome.tabs.create({ url: 'https://askamit.org/Watchman/Watchman.html#partner' });
  chrome.notifications.clear(id);
});
