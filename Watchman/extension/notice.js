const q = new URLSearchParams(location.search), kind = q.get('k'), target = q.get('u') || '';
let url = null; try { const u = new URL(target); if (/^https?:$/.test(u.protocol)) url = u; } catch (e) {}
document.getElementById('why').textContent = {
  adult: 'The family filter lists it as an adult site.',
  harmful: 'The security filter lists it as dangerous to your computer. This is about safety, not about you.',
  own: 'It is on the list you made for yourself.'
}[kind] || '';
document.getElementById('back').onclick = () => { location.href = 'https://askamit.org/Watchman/Watchman.html'; };
const allow = document.getElementById('allow');
if (kind !== 'adult' || !url) allow.hidden = true;
if (kind === 'harmful') document.querySelector('a[href$="noticed"]').hidden = true;
allow.onclick = () => {
  let s = 60; allow.disabled = true;
  const t = setInterval(async () => {
    allow.textContent = `Wait ${--s} seconds`;
    if (s > 0) return;
    clearInterval(t); allow.disabled = false; allow.textContent = 'Let it through';
    allow.onclick = async () => {
      const { allowed = [] } = await chrome.storage.local.get('allowed');
      await chrome.storage.local.set({ allowed: [...new Set([...allowed, url.hostname])] });
      location.href = url.href;
    };
  }, 1000);
};
