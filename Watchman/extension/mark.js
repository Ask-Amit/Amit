// lets the Watchman page show whether the browser watch is running here
chrome.storage.local.get('on').then(({ on = true }) =>
  document.documentElement.setAttribute('data-watchman-ext', on ? 'on' : 'off'));
