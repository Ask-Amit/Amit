// lets the Watchman page show whether the browser watch is running here
chrome.storage.local.get('on').then(({ on = true }) =>
  document.documentElement.setAttribute('data-watchman-ext', on ? 'on' : 'off'));

// the Watchman page hands this computer its alert key
window.addEventListener('message', e => {
  if (e.source !== window || e.origin !== location.origin) return;
  const t = e.data && e.data.watchmanAlertKey;
  if (typeof t === 'string' && /^[0-9a-f]{64}$/.test(t)) chrome.storage.local.set({ alertToken: t }).then(() => window.postMessage({ watchmanAlertsOn: true }, location.origin));
});
