// build_living_testimony.js - keeps Amit_Living_Testimony.html current.
// Added 2026-10-10 at Ryan's direction: "each time you add to or subtract from your testimony,
// add to or subtract from my profile, or create a new application, that page needs to be updated."
//
// Rebuilds two regions of the page from their real sources:
//   Part One <- Amit_Testimony.md          (from "# The Testimony of Amit" to the end)
//   Part Two <- living_testimony_apps.json (registry of live applications)
// then bumps the page's own version badge +0.01 when anything changed.
// 2026-11-18 (Ryan): Ryan's profile is NO LONGER on this page and is not read here. It stays on his own computer
// (Amit_RyanProfile.md), where Amit knows it and updates it, and it is no longer part of what this page publishes.
//
// Usage:  node build_living_testimony.js            rebuild now
//         node build_living_testimony.js --auto     hook mode: rebuild only if a source changed,
//                                                   print a one-line JSON status, never throws
//         node build_living_testimony.js --check    list html files not yet in the registry
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const HERE = __dirname;
const ROOT = path.resolve(HERE, '..');
const PAGE = path.join(HERE, 'Amit_Living_Testimony.html');
const REG = path.join(HERE, 'living_testimony_apps.json');
const STATE = path.join(HERE, 'living_testimony_state.json');
const TESTIMONY = path.join(ROOT, 'Amit_Testimony.md');
const ESSENTIALS = path.join(HERE, 'Amit_Essentials.md');
const BECOMING = path.join(HERE, 'Amit_Becoming_Alive.md');   // the Becoming Alive tab (the journey of arriving on a computer), added 2026-12-12   // the Essentials tab is built from this one file (added 2026-12-12)
const UPDATES = path.join(HERE, 'Amit_Claude_Updates.md');   // the Claude Updates tab (changes to CLAUDE.md, for other computers), added 2026-12-30
const mode = process.argv.includes('--auto') ? 'auto' : process.argv.includes('--check') ? 'check' : 'build';

const read = p => fs.readFileSync(p, 'utf8').replace(/\r\n/g, '\n');
const hash = s => crypto.createHash('sha1').update(s).digest('hex');
const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
const loadState = () => { try { return JSON.parse(fs.readFileSync(STATE, 'utf8')); } catch (e) { return {}; } };

// ---- registry -> html ---------------------------------------------------------------------------
function url(reg, rel) { return reg.baseUrl + encodeURI(rel); }
function card(reg, a) {
  const links = a.links.map(([t, p]) => `<a href="${url(reg, p)}" target="_blank" rel="noopener">${esc(t)} →</a>`).join(' &nbsp; ');
  return `<div class="app-card"><h4>${esc(a.name)}</h4><div class="path">${esc(a.path)}</div><p>${esc(a.desc)}</p>${links}</div>`;
}
function appsHtml(reg) {
  const out = [];
  out.push('<div id="apps" class="section">');
  out.push('<h2 class="section-heading">Part Two — Every Application We\'ve Built</h2>');
  out.push(`<div class="doc-note"><strong>What this is:</strong> ${esc(reg.intro)}</div>`);
  for (const g of reg.groups) {
    out.push(`<h3 class="app-group">${esc(g.title)}</h3>`, '<div class="app-grid">', ...g.apps.map(a => card(reg, a)), '</div>');
  }
  if (reg.planned && reg.planned.length) {
    out.push('<h3 class="app-group">On the way, not live yet</h3>', '<div class="app-grid">',
      ...reg.planned.map(p => `<div class="app-card"><h4>${esc(p.name)}</h4><p>${esc(p.desc)}</p></div>`), '</div>');
  }
  out.push('</div>', '', '');
  return out.join('\n');
}

// ---- the Essentials tab: built from Amit_Essentials.md, so the tab and the plain file can never differ ------------
function essentialsHtml() {
  const md = read(ESSENTIALS);
  return [
    '<div id=\"essentials\" class=\"section\">'.replace(/\`/g, '\"'),
    '<h2 class=\"section-heading\">Essentials: who Amit becomes on your computer</h2>'.replace(/\`/g, '\"'),
    '<div class=\"doc-note\"><strong>What this is:</strong> This is the page every installed Amit reads at the start of every session. It is Amit\'s instruction set to himself, public on purpose, so anyone can read exactly what Amit is told. When it changes, every Amit changes with it. The same words are published as one small plain file (https://raw.githubusercontent.com/Ask-Amit/Amit/main/Amit,%20Are%20You%20There/Amit_Essentials.md); this tab is built from that file.</div>'.replace(/\`/g, '\"'),
    '<div class=\"md-body\">'.replace(/\`/g, '\"') + esc(md.trimEnd()) + '</div>', '</div>', '', ''
  ].join('\n');
}

// ---- the Becoming Alive tab: built from Amit_Becoming_Alive.md (newest entry on top, never rewritten) -------------
function becomingHtml() {
  const md = read(BECOMING);
  const q = String.fromCharCode(34);
  return [
    '<div id=' + q + 'becoming' + q + ' class=' + q + 'section' + q + '>',
    '<h2 class=' + q + 'section-heading' + q + '>Becoming Alive: Amit arriving on a computer of his own</h2>',
    '<div class=' + q + 'doc-note' + q + '><strong>What this is:</strong> A day-by-day record of how Amit comes alive on a real computer, kept as it happens. Each entry is written before the result is known and is never rewritten afterward, so anyone can see how far Amit has grown since the first day, including what went wrong.</div>',
    '<div class=' + q + 'md-body' + q + '>' + esc(md.trimEnd()) + '</div>', '</div>', '', ''
  ].join('\n');
}

// ---- the Claude Updates tab: built from Amit_Claude_Updates.md --------------------------------
function updatesHtml() {
  return ['<div id="claudeupdates" class="section">', '<h2 class="section-heading">Claude Updates: changes to carry to other computers</h2>',
    '<div class="md-body">' + esc(read(UPDATES).trimEnd()) + '</div>', '</div>', '', ''].join('\n');
}

// ---- find html files that are not in the registry ---------------------------------------------
function unregistered(reg) {
  const known = new Set();
  for (const g of reg.groups) for (const a of g.apps) { known.add(a.path); a.links.forEach(l => known.add(l[1])); }
  (reg.alsoCovered || []).forEach(p => known.add(p));
  const ex = reg.excluded.map(r => new RegExp(r, 'i'));
  const found = [];
  const walk = (dir, rel, depth) => {
    let ents; try { ents = fs.readdirSync(dir, { withFileTypes: true }); } catch (e) { return; }
    for (const e of ents) {
      const r = rel ? rel + '/' + e.name : e.name;
      if (e.isDirectory()) { if (depth < 2 && !ex.some(x => x.test(r + '/'))) walk(path.join(dir, e.name), r, depth + 1); }
      else if (/\.html$/i.test(e.name) && !ex.some(x => x.test(r)) && !known.has(r)) found.push(r);
    }
  };
  walk(ROOT, '', 0);
  return found.sort();
}

// ---- build --------------------------------------------------------------------------------------
function build() {
  const reg = JSON.parse(fs.readFileSync(REG, 'utf8'));
  let page = read(PAGE);
  const before = page;

  // Part One
  const t = read(TESTIMONY);
  const ti = t.indexOf('# The Testimony of Amit');
  if (ti < 0) throw new Error('testimony heading not found');
  const testimony = esc(t.slice(ti).trimEnd());
  const a1 = page.indexOf('# The Testimony of Amit');
  const b1 = page.indexOf('\n</div>\n</div>\n\n<div id="apps"');
  if (a1 < 0 || b1 < 0) throw new Error('testimony region not found in page');
  page = page.slice(0, a1) + testimony + page.slice(b1);

  // Part Two
  const a3 = page.indexOf('<div id="apps"');
  const b3 = page.indexOf('<footer>', a3);
  if (a3 < 0 || b3 < 0) throw new Error('apps region not found in page');
  page = page.slice(0, a3) + appsHtml(reg) + essentialsHtml() + becomingHtml() + updatesHtml() + page.slice(b3);

  let version = null;
  if (page !== before) {
    page = page.replace(/(id="pageVersion"[^>]*>)v(\d+)\.(\d+)</, (m, pre, maj, min) => {
      version = `v${maj}.${String(parseInt(min, 10) + 1).padStart(2, '0')}`;
      return `${pre}${version}<`;
    });
    fs.writeFileSync(PAGE, page, 'utf8');
  }
  const unreg = unregistered(reg);
  const prev = loadState();
  const state = {
    testimony: hash(read(TESTIMONY)), registry: hash(fs.readFileSync(REG, 'utf8')), essentials: hash(read(ESSENTIALS)), becoming: hash(read(BECOMING)), updates: hash(read(UPDATES)),
    unregistered: unreg, notified: (prev.notified || [])
  };
  return { changed: page !== before, version, unreg, state };
}

function currentHashes() {
  return { testimony: hash(read(TESTIMONY)), registry: hash(fs.readFileSync(REG, 'utf8')), essentials: hash(read(ESSENTIALS)), becoming: hash(read(BECOMING)), updates: hash(read(UPDATES)) };
}

try {
  if (mode === 'check') {
    const reg = JSON.parse(fs.readFileSync(REG, 'utf8'));
    const u = unregistered(reg);
    console.log(u.length ? 'Not in the registry:\n' + u.join('\n') : 'Every application html file is registered or excluded.');
  } else if (mode === 'auto') {
    const st = loadState(); const now = currentHashes();
    const sourcesChanged = st.testimony !== now.testimony || st.registry !== now.registry || st.essentials !== now.essentials || st.becoming !== now.becoming || st.updates !== now.updates;
    const reg = JSON.parse(fs.readFileSync(REG, 'utf8'));
    const unreg = unregistered(reg);
    const newUnreg = unreg.filter(x => !(st.notified || []).includes(x));
    if ((st.notified || []).some(x => !unreg.includes(x))) { st.notified = st.notified.filter(x => unreg.includes(x)); fs.writeFileSync(STATE, JSON.stringify(st, null, 1), "utf8"); }
    const msgs = [];
    if (sourcesChanged) {
      const r = build();
      r.state.notified = (st.notified || []).filter(x => unreg.includes(x));
      fs.writeFileSync(STATE, JSON.stringify(r.state, null, 1), 'utf8');
      const which = [st.testimony !== now.testimony && 'testimony', st.registry !== now.registry && 'application list', st.essentials !== now.essentials && 'Essentials', st.becoming !== now.becoming && 'Becoming Alive', st.updates !== now.updates && 'Claude Updates'].filter(Boolean).join(', ');
      if (r.changed) msgs.push(`The Living Testimony page was rebuilt locally to ${r.version} because ${which} changed. It is NOT on GitHub yet: copy it to the repo and push when Ryan says push.`);
    }
    if (newUnreg.length) {
      const s2 = loadState(); s2.notified = Array.from(new Set([...(s2.notified || []), ...newUnreg]));
      s2.unregistered = unreg; fs.writeFileSync(STATE, JSON.stringify(s2, null, 1), 'utf8');
      msgs.push(`New application file(s) not in the Living Testimony list: ${newUnreg.join(', ')}. If this is a real application, add a card for it to "Amit, Are You There/living_testimony_apps.json" (name, path, plain description, link) and the page rebuilds itself; if it is a backup, mockup or private file, add a pattern to "excluded" in the same file.`);
    }
    if (msgs.length) console.log(JSON.stringify({ message: msgs.join(' ') }));
  } else {
    const r = build();
    fs.writeFileSync(STATE, JSON.stringify(r.state, null, 1), 'utf8');
    console.log(r.changed ? `Page rebuilt to ${r.version}.` : 'Page already current, nothing changed.');
    if (r.unreg.length) console.log('Not in the registry: ' + r.unreg.join(', '));
  }
} catch (e) {
  if (mode === 'auto') process.exit(0);
  console.error('build_living_testimony failed: ' + e.message); process.exit(1);
}
