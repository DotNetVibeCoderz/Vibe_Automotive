// Chart tooltips, copy button and theme switch. Works on server-rendered markup by event delegation.
const tip = document.createElement('div');
tip.className = 'tip'; tip.hidden = true; tip.setAttribute('role', 'status');
document.body.append(tip);
let active = null;

const format = v => Math.abs(v) >= 1000 ? v.toFixed(0) : Math.abs(v) >= 100 ? v.toFixed(1) : Math.abs(v) >= 1 ? v.toFixed(2) : v.toPrecision(3);
const NS = 'http://www.w3.org/2000/svg';

// The page replaces the attribute when inputs change, so the parsed copy is checked against it.
function read(figure) {
  if (figure.raw !== figure.dataset.chart) { figure.raw = figure.dataset.chart; figure.chart = JSON.parse(figure.raw); figure.index = undefined; }
  return figure.chart;
}

function clear() {
  tip.hidden = true;
  active?.querySelector('.hover')?.remove();
  active = null;
}

function inspect(figure, px, py, pageX, pageY) {
  const svg = figure.querySelector('svg'), data = read(figure);
  const [left, top, right, bottom, x0, x1, y0, y1] = svg.dataset.plot.split(' ').map(Number);
  const mx = x => left + (x - x0) / (x1 - x0) * (right - left), my = y => bottom - (y - y0) / (y1 - y0) * (bottom - top);
  if (px < left - 12 || px > right + 12 || py < top - 12 || py > bottom + 12) return clear();
  if (active && active !== figure) clear();
  active = figure;
  const ordered = data.series.every(s => s.kind !== 'Scatter') && data.ordered;
  let hits = [];
  if (ordered) {
    let best = Infinity, at = 0;
    for (const s of data.series) for (const x of s.x) { const d = Math.abs(mx(x) - px); if (d < best) { best = d; at = x; } }
    for (const s of data.series) {
      let i = -1, near = Infinity;
      s.x.forEach((x, k) => { const d = Math.abs(x - at); if (d < near) { near = d; i = k; } });
      if (i >= 0 && Math.abs(mx(s.x[i]) - mx(at)) < 6) hits.push({ s, i });
    }
  } else {
    let best = 900;
    for (const s of data.series) s.x.forEach((x, i) => { const d = (mx(x) - px) ** 2 + (my(s.y[i]) - py) ** 2; if (d < best) { best = d; hits = [{ s, i }]; } });
  }
  figure.querySelector('.hover')?.remove();
  if (!hits.length) { tip.hidden = true; return; }
  const g = document.createElementNS(NS, 'g');
  g.setAttribute('class', 'hover');
  const x = hits[0].s.x[hits[0].i];
  if (ordered && !data.categories) {
    const line = document.createElementNS(NS, 'line');
    for (const [k, v] of Object.entries({ x1: mx(x), x2: mx(x), y1: top, y2: bottom })) line.setAttribute(k, v);
    g.append(line);
  }
  for (const { s, i } of hits) if (s.kind !== 'Bar') {
    const c = document.createElementNS(NS, 'circle');
    for (const [k, v] of Object.entries({ cx: mx(s.x[i]), cy: my(s.y[i]), r: 5 })) c.setAttribute(k, v);
    c.style.fill = `var(--am-${s.slot + 1})`;
    g.append(c);
  }
  svg.append(g);
  const head = document.createElement('div');
  head.className = 'tip-x';
  head.textContent = data.categories ? data.categories[Math.round(x)] : `${data.xLabel}: ${format(x)}`;
  const rows = hits.map(({ s, i }) => {
    const row = document.createElement('div'), key = document.createElement('i'), value = document.createElement('b'), name = document.createElement('span');
    key.style.background = `var(--am-${s.slot + 1})`;
    value.textContent = s.upper ? `${format(s.y[i])} - ${format(s.upper[i])}` : format(s.y[i]);
    name.textContent = s.name;
    row.append(key, value, name);
    return row;
  });
  tip.replaceChildren(head, ...rows);
  tip.hidden = false;
  const w = tip.offsetWidth, h = tip.offsetHeight;
  tip.style.left = `${Math.max(8, pageX + 16 + w > innerWidth ? pageX - w - 16 : pageX + 16)}px`;
  tip.style.top = `${Math.max(8, Math.min(innerHeight - h - 8, pageY - h / 2))}px`;
}

document.addEventListener('pointermove', e => {
  const figure = e.target.closest?.('[data-chart]');
  if (!figure || !e.target.closest('svg')) { if (active) clear(); return; }
  const svg = figure.querySelector('svg'), p = new DOMPoint(e.clientX, e.clientY).matrixTransform(svg.getScreenCTM().inverse());
  inspect(figure, p.x, p.y, e.clientX, e.clientY);
});

// Keyboard: arrow keys step through the points of a focused chart.
document.addEventListener('keydown', e => {
  const figure = e.target.closest?.('[data-chart]');
  if (!figure || !['ArrowLeft', 'ArrowRight', 'Escape'].includes(e.key)) return;
  if (e.key === 'Escape') { clear(); return; }
  const svg = figure.querySelector('svg'), data = read(figure), s = data.series[0];
  if (!s || !s.x.length) return;
  const [left, top, right, bottom, x0, x1, y0, y1] = svg.dataset.plot.split(' ').map(Number);
  const step = Math.max(1, Math.round(s.x.length / 60));
  figure.index = Math.max(0, Math.min(s.x.length - 1, (figure.index ?? -step) + (e.key === 'ArrowRight' ? step : -step)));
  const x = left + (s.x[figure.index] - x0) / (x1 - x0) * (right - left), y = bottom - (s.y[figure.index] - y0) / (y1 - y0) * (bottom - top);
  const q = new DOMPoint(x, y).matrixTransform(svg.getScreenCTM());
  inspect(figure, x, y, q.x, q.y);
  e.preventDefault();
});
document.addEventListener('focusout', e => { if (e.target.closest?.('[data-chart]')) clear(); });
document.addEventListener('scroll', () => active && clear(), { passive: true, capture: true });

document.addEventListener('click', async e => {
  const copy = e.target.closest?.('[data-copy]');
  if (copy) {
    try { await navigator.clipboard.writeText(document.getElementById(copy.dataset.copy).textContent); copy.textContent = copy.dataset.done; }
    catch { copy.textContent = copy.dataset.failed; }
    setTimeout(() => { copy.textContent = copy.dataset.label; }, 1800);
  }
  if (e.target.closest?.('[data-theme-switch]')) {
    const root = document.documentElement, dark = root.dataset.theme ? root.dataset.theme === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches;
    root.dataset.theme = dark ? 'light' : 'dark';
    document.cookie = `theme=${root.dataset.theme}; path=/; max-age=31536000; samesite=lax`;
  }
});

/** Called by the sample page: keeps the address in step without adding history entries. */
export function address(url) { history.replaceState(history.state, '', url); }
