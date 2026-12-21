// Rerun the Study. The page only presents: the plans, the task generator, the learners, the scores, the archive
// comparison and the hashes all run in C# (StudySession) on the frozen study code, compiled to WebAssembly.

import { startStudyEngine } from '../engine.js?v=dev';
import { cardSvg } from '../adam.js?v=dev';
import { createTracePlayer } from '../trace-player.js?v=dev';

const $ = id => document.getElementById(id);
const esc = s => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;');
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const pause = () => new Promise(r => setTimeout(r, 0));
const pct = (e, n) => n ? (100 * e / n).toFixed(2) + '%' : '–';
const fmt = n => n.toLocaleString('en-US');

const ARMS = {
  A: { name: 'A · keeps the byte', short: 'A', note: 'the experienced learner' },
  B: { name: 'B · byte reset', short: 'B', note: 'same program, learned byte set to 0' },
  C: { name: 'C · fixed rule', short: 'C', note: 'the strongest fixed rule from development' },
};
const CARD = ['Red circle', 'Red square', 'Blue circle', 'Blue square'];
const ACTION = ['Stand', 'Sit'];
const FEATURE = ['color', 'shape'];

let engine = null;
const S = { detail: null, frames: [], pos: 0, timer: null, label: '', source: null };

// ---------- One history ----------

function framesOf(d) {
  const f = [];
  const learn = d.sources.find(s => s.arm.includes('A'));
  learn.tasks.forEach((t, k) => t.cards.forEach((_, i) => f.push({ kind: 'source', task: k, pos: i })));
  f.push({ kind: 'split' });
  d.targets[0].tasks.forEach((t, k) => t.cards.forEach((_, i) => f.push({ kind: 'target', task: k, pos: i })));
  f.push({ kind: 'tally' });
  return f;
}

function show(detail, label, source) {
  stopPlay();
  S.detail = detail;
  S.frames = framesOf(detail);
  S.label = label;
  S.source = source;
  $('st-range').max = String(S.frames.length - 1);
  const r = detail.result;
  const arch = $('st-archive');
  if (r.matchesArchive === true) { arch.className = 'st-archive ok'; arch.textContent = `✓ Matches its archived line byte for byte`; }
  else if (r.matchesArchive === false) { arch.className = 'st-archive bad'; arch.textContent = `✗ Differs from its archived line`; }
  else { arch.className = 'st-archive explore'; arch.textContent = 'Exploratory: not part of the registered study'; }
  const strat = `${FEATURE[r.axis]} predicts in practice${r.mismatch ? `, ${FEATURE[1 - r.axis]} in the new tasks` : ''}`;
  $('st-history-note').textContent = `${label} · ${strat} · ${fmt(r.instructions)} VM instructions.`;
  S.history = (S.history ?? 0) + 1;   // a new history: any replay on screen belongs to the old one
  go(0);
}

function card(d, arm, phase, k, i) {
  const runs = phase === 'source' ? d.sources : d.targets;
  const run = runs.find(r => phase === 'source' ? r.arm.includes(arm) : r.arm === arm);
  return run.tasks[k].cards[i];
}

function meter(value, lit) {
  return `<span class="st-meter" aria-label="RAM[0] = ${value}">${[-4, -3, -2, -1, 0, 1, 2, 3, 4].map(v =>
    `<i class="${v === value ? 'on' : ''}${v === 0 ? ' zero' : ''}">${v === value ? v : ''}</i>`).join('')}</span>` +
    `<span class="st-meter-ends"><span>favors shape</span><b class="${lit ? 'lit' : ''}">RAM[0] = ${value}</b><span>favors color</span></span>`;
}

function basisLine(c, mode) {
  const byte = mode === 'adaptive' ? ` + byte ${c.regulatorBefore}` : '';
  return `<span class="st-basis">color |${c.votes[0]}|${byte} = ${c.colorScore} vs shape |${c.votes[1]}| = ${c.shapeScore} → ` +
    `${c.basis} forecast</span>`;
}

function answerBox(c, task, hiddenNote = true) {
  return `<div class="st-answer ${reduced ? '' : 'delay'}">
    <span class="st-tag">Then the answer arrives</span>
    <b>${ACTION[c.outcome]}</b>${c.flipped ? ' <span class="st-flip" title="The evaluator flips 1 answer in 20">flipped as noise</span>' : ''}
    ${hiddenNote ? `<span class="muted small">Only the evaluator knows this task follows ${FEATURE[task.axis]}, with polarity ${task.polarity}.</span>` : ''}
  </div>`;
}

function renderSource(f) {
  const d = S.detail;
  const run = d.sources.find(r => r.arm.includes('A'));
  const task = run.tasks[f.task];
  const c = task.cards[f.pos];
  const verdict = c.correct ? '<span class="ok">✓ right</span>' : '<span class="bad">✗ wrong</span>';
  return `<div class="st-card-col">${cardSvg(c.cue, 88)}<span class="card-name">${CARD[c.cue]}</span></div>
    <div class="st-body">
      <p class="st-where">Practice task ${f.task + 1} of 4 · card ${f.pos + 1} of 12 · the one learner that A and B will share</p>
      <p class="st-pred">Predicts <b>${ACTION[c.prediction]}</b> ${basisLine(c, run.mode)}</p>
      ${answerBox(c, task)}
      <p class="st-verdict">${verdict}${c.regulatorAfter !== c.regulatorBefore
        ? ` · the ${c.regulatorAfter > c.regulatorBefore ? 'color' : 'shape'} forecast was right where the other was wrong, so RAM[0] moves ${c.regulatorBefore} → <b>${c.regulatorAfter}</b>` : ''}</p>
      ${meter(c.regulatorAfter, c.regulatorAfter !== c.regulatorBefore)}
    </div>`;
}

function renderSplit() {
  const d = S.detail;
  const acq = d.result.acquiredRegulator;
  const learnErr = d.sources.find(r => r.arm.includes('A')).tasks.flatMap(t => t.cards).filter(c => !c.correct).length;
  const c = d.sources.find(r => r.arm === 'C');
  const cErr = c ? c.tasks.flatMap(t => t.cards).filter(x => !x.correct).length : null;
  const favors = acq > 0 ? 'color' : acq < 0 ? 'shape' : 'neither feature';
  return `<div class="st-body wide">
    <p class="st-where">The checkpoint after practice</p>
    <p>After 48 practice cards (${learnErr} wrong), the learner's byte is <b>RAM[0] = ${acq}</b>: it favors ${favors}. The study now makes two copies of this checkpoint with identical bytecode. The runner checks that every task answer, vote, forecast and inbox is cleared in both. The only difference is one byte.</p>
    <div class="st-arms">
      <div class="st-arm a"><h3>${ARMS.A.name}</h3>${meter(acq, true)}</div>
      <div class="st-arm b"><h3>${ARMS.B.name}</h3>${meter(0, false)}</div>
      <div class="st-arm c"><h3>${ARMS.C.name}</h3><p class="small">No preference byte. It practiced on the same ${c ? c.tasks.length * 12 : 48} cards with its own program${cErr != null ? ` (${cErr} wrong)` : ''}; on a tie it uses color.</p></div>
    </div>
    <p class="muted small">Each new task starts from this checkpoint again, so nothing learned about one new task's answers carries into the next. Only A's byte carries.</p>
  </div>`;
}

function renderTarget(f) {
  const d = S.detail;
  const a = card(d, 'A', 'target', f.task, f.pos);
  const task = d.targets[0].tasks[f.task];
  const differ = ['A', 'B', 'C'].map(x => card(d, x, 'target', f.task, f.pos).prediction);
  const ab = differ[0] !== differ[1];
  return `<div class="st-card-col">${cardSvg(a.cue, 88)}<span class="card-name">${CARD[a.cue]}</span></div>
    <div class="st-body">
      <p class="st-where">New task ${f.task + 1} of 4 · card ${f.pos + 1} of 8${f.pos === 0 ? ' · no learner can know this task\'s answers yet' : ''}</p>
      <div class="st-arms">${['A', 'B', 'C'].map(x => {
        const c = card(d, x, 'target', f.task, f.pos);
        const run = d.targets.find(r => r.arm === x);
        return `<div class="st-arm ${x.toLowerCase()}${ab && x !== 'C' ? ' differs' : ''}">
          <h3>${ARMS[x].name}</h3>
          ${run.mode === 'adaptive' ? `<span class="byte${x === 'A' ? ' lit' : ''}">RAM[0] <b>${c.regulatorBefore}</b></span>` : '<span class="byte">no byte</span>'}
          <p class="st-pred">Predicts <b>${ACTION[c.prediction]}</b> <span class="${c.correct ? 'ok' : 'bad'} st-mark">${c.correct ? '✓' : '✗'}</span></p>
          ${basisLine(c, run.mode)}
        </div>`;
      }).join('')}</div>
      ${answerBox(a, task)}
      ${ab ? `<p class="st-diff">A and B saw the same card with the same votes. Only the byte differs, and it tipped the comparison. <button type="button" class="text-btn" data-why>Why, instruction by instruction?</button></p>` : ''}
    </div>`;
}

function renderTally() {
  const r = S.detail.result;
  return `<div class="st-body wide">
    <p class="st-where">${esc(S.label)} · the new tasks</p>
    <div class="st-arms">${r.arms.map(a => `<div class="st-arm ${a.arm.toLowerCase()}">
      <h3>${ARMS[a.arm].name}</h3>
      <p class="st-big">${a.errors} <span class="muted">wrong of ${a.n}</span></p>
      <p class="small muted">By card position: ${a.positionErrors.join(' · ')}</p>
    </div>`).join('')}</div>
    <p class="small">${r.matchesArchive === true ? '✓ These numbers come from a run that reproduces its archived line byte for byte.'
      : r.matchesArchive === false ? '✗ This run does not match its archived line.' : 'This history is not part of the study. Its numbers are exploratory.'}
      One history is a small sample. The whole panel below is the evidence.</p>
  </div>`;
}

function renderGrids() {
  const d = S.detail;
  const f = S.frames[S.pos];
  const upto = f.kind === 'tally' ? Infinity : f.kind === 'target' ? f.task * 8 + f.pos : -1;
  $('st-grids').innerHTML = `<p class="small-heading">New tasks · ✗ marks a wrong prediction</p>` + d.targets.map(run =>
    `<div class="st-grid-row"><span class="st-grid-name">${ARMS[run.arm].short}</span><span class="st-cells">${run.tasks.map((t, k) =>
      `<span class="st-task">${t.cards.map((c, i) => {
        const idx = k * 8 + i;
        const cls = idx > upto ? 'future' : c.correct ? 'right' : 'wrong';
        const here = f.kind === 'target' && f.task === k && f.pos === i ? ' here' : '';
        return `<i class="${cls}${here}" title="${ARMS[run.arm].short}, task ${k + 1}, card ${i + 1}${idx > upto ? '' : c.correct ? ': right' : ': wrong'}">${idx <= upto && !c.correct ? '✗' : ''}</i>`;
      }).join('')}</span>`).join('')}</span><span class="st-grid-total">${run.tasks.flatMap((t, k) => t.cards.filter((c, i) => k * 8 + i <= upto && !c.correct)).length}</span></div>`).join('');
}

function go(pos) {
  S.pos = Math.max(0, Math.min(S.frames.length - 1, pos));
  const f = S.frames[S.pos];
  const stage = $('st-stage');
  stage.dataset.kind = f.kind;
  stage.innerHTML = f.kind === 'source' ? renderSource(f) : f.kind === 'split' ? renderSplit() : f.kind === 'target' ? renderTarget(f) : renderTally();
  for (const li of $('st-phases').children) li.classList.toggle('on', li.dataset.phase === f.kind);
  $('st-range').value = String(S.pos);
  $('st-count').textContent = `${S.pos + 1} / ${S.frames.length}`;
  $('st-prev').disabled = $('st-first').disabled = S.pos === 0;
  $('st-next').disabled = $('st-last').disabled = S.pos === S.frames.length - 1;
  renderGrids();
  syncWhy();
}

function disagreesAt(i) {
  const f = S.frames[i];
  if (f?.kind !== 'target') return false;
  return card(S.detail, 'A', 'target', f.task, f.pos).prediction !== card(S.detail, 'B', 'target', f.task, f.pos).prediction;
}

function nextDivergence() {
  for (let i = S.pos + 1; i < S.frames.length; i++) if (disagreesAt(i)) return i;
  for (let i = 0; i <= S.pos; i++) if (disagreesAt(i)) return i;
  return -1;
}

function stopPlay() {
  if (S.timer) clearInterval(S.timer);
  S.timer = null;
  $('st-play').textContent = '▶ Play';
}

function play() {
  if (S.timer) { stopPlay(); return; }
  if (S.pos >= S.frames.length - 1) go(0);
  $('st-play').textContent = '❚❚ Pause';
  S.timer = setInterval(() => {
    if (S.pos >= S.frames.length - 1) { stopPlay(); return; }
    go(S.pos + 1);
  }, reduced ? 1600 : 1100);
}

// ---------- Why: both decisions replayed from the recording ----------

const players = {};
const whyKey = () => `${S.history}:${S.pos}`;

// A replay belongs to one card of one history. Moving to another card or history clears it, and the disclosure is
// offered only where A and B disagree.
function syncWhy() {
  const why = $('st-why');
  if (S.whyKey !== whyKey()) {
    Object.values(players).forEach(p => p.stop());
    $('st-why-body').innerHTML = '';
    S.whyKey = null;
    why.open = false;
  }
  why.hidden = !disagreesAt(S.pos);
}
function cellClass(i) {
  return i === 0 ? 'g-pref' : i === 1 || i === 2 ? 'g-votes' : i === 7 || i === 8 ? 'g-fore' : i === 9 || i === 11 || i === 12 ? 'g-card' : '';
}
const NAMES = { 0: 'preference', 1: 'color votes', 2: 'shape votes', 7: 'color forecast', 8: 'shape forecast', 9: 'last card', 10: 'waiting flag', 11: 'color bit', 12: 'shape bit' };

function openWhy({ scroll = true } = {}) {
  const f = S.frames[S.pos];
  if (!disagreesAt(S.pos)) return;
  stopPlay();
  S.whyKey = whyKey();
  const body = $('st-why-body');
  const arms = ['A', 'B'];
  const traces = arms.map(x => engine.trace(S.detail.targets.find(r => r.arm === x).key, f.task, f.pos));
  const bad = traces.find(t => !t.ok);
  if (bad) { body.innerHTML = `<p class="notice">${esc(bad.message)}</p>`; $('st-why').open = true; return; }
  body.innerHTML = `<p class="muted small">New task ${f.task + 1}, card ${f.pos + 1}. Each player replays the activation the learner recorded while the study's runner played this card. The replay is checked against the machine: the recorded writes must reproduce its RAM exactly. Compare the step <code>LDR R3 0</code>, which reads the byte, and the <code>GT</code> that follows.</p>
    <div class="st-why-grid">${arms.map(x => `<section><h3>${ARMS[x].name}</h3><p class="mx-summary" id="why-sum-${x}"></p><div id="why-${x}"></div></section>`).join('')}</div>
    <ul class="mx-legend"><li><i class="g-pref"></i>RAM[0] preference</li><li><i class="g-votes"></i>votes</li><li><i class="g-fore"></i>forecasts</li><li><i class="g-card"></i>card</li></ul>`;
  arms.forEach((x, n) => {
    const t = traces[n].trace;
    players[x] = createTracePlayer($(`why-${x}`), {
      cellClass, cellTitle: i => NAMES[i] ? `RAM[${i}] ${NAMES[i]}` : `RAM[${i}]`,
      showValue: (i, v) => (i <= 2 && v > 127 ? v - 256 : v),
      arrival: () => `The card arrives. RAM holds this task's votes so far and the byte; registers start at zero.`,
    });
    players[x].load(t, engine.programs.adaptive, { pos: t.steps.length });
    $(`why-sum-${x}`).innerHTML = `${t.verified ? '<span class="ok">✓ replay matches the machine</span>' : '<span class="bad">Not verified</span>'} · RAM[0] = ${t.ramBefore[0] > 127 ? t.ramBefore[0] - 256 : t.ramBefore[0]} · ${t.steps.length} instructions · sends ${ACTION[card(S.detail, x, 'target', f.task, f.pos).prediction]}`;
  });
  $('st-why').open = true;
  if (scroll) $('st-why').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
}

// ---------- The whole panel ----------

const PANEL = { running: false, stop: false, times: [] };

function chart(progress) {
  const W = 520, H = 220, L = 44, R = 16, T = 14, B = 34;
  const series = progress.arms.map(a => a.positionErrors);
  const max = Math.max(10, ...series.flat());
  const x = i => L + i * (W - L - R) / 7;
  const y = v => T + (H - T - B) * (1 - v / max);
  const ticks = [0, max / 2, max].map(v => Math.round(v));
  const cls = ['a', 'b', 'c'];
  return `<svg class="pn-svg" viewBox="0 0 ${W} ${H}" role="img" aria-label="Errors by card position for A, B and C. The table below it lists every value.">
    ${ticks.map(v => `<line x1="${L}" x2="${W - R}" y1="${y(v)}" y2="${y(v)}" class="grid"/><text x="${L - 8}" y="${y(v) + 4}" text-anchor="end">${v}</text>`).join('')}
    ${[0, 1, 2, 3, 4, 5, 6, 7].map(i => `<text x="${x(i)}" y="${H - 12}" text-anchor="middle">${i + 1}</text>`).join('')}
    <text x="${(L + W - R) / 2}" y="${H - 0}" text-anchor="middle" class="axis">card position in a new task</text>
    ${series.map((s, k) => `<polyline class="ln ${cls[k]}" points="${s.map((v, i) => `${x(i)},${y(v)}`).join(' ')}"/>` +
      s.map((v, i) => `<circle class="pt ${cls[k]}" cx="${x(i)}" cy="${y(v)}" r="3.5"><title>${'ABC'[k]}, position ${i + 1}: ${v}</title></circle>`).join('')).join('')}
  </svg><p class="pn-legend"><span class="a">A keeps the byte</span><span class="b">B byte reset</span><span class="c">C fixed rule</span></p>`;
}

function panelTable(p, reference) {
  return `<table><caption>${p.completed} of ${p.total} histories${reference ? ' · reported values in brackets' : ''}</caption>
    <thead><tr><th scope="col">Learner</th><th scope="col">Errors</th><th scope="col">Rate</th><th scope="col">Color predicts</th><th scope="col">Shape predicts</th></tr></thead>
    <tbody>${p.arms.map(a => `<tr class="${a.arm === 'A' ? 'row-a' : ''}"><th scope="row">${ARMS[a.arm].name}</th>
      <td>${fmt(a.errors)}${reference ? ` <span class="muted">[${reference.errors[a.arm]}]</span>` : ''}</td><td>${pct(a.errors, a.n)}</td>
      <td>${a.errorsByAxis[0]} / ${fmt(a.nByAxis[0])}</td><td>${a.errorsByAxis[1]} / ${fmt(a.nByAxis[1])}</td></tr>`).join('')}</tbody></table>`;
}

// The chart's numbers as text: every card position for every learner.
function positionsTable(p) {
  const n = p.arms[0]?.positionErrors.length ?? 8;
  return `<table class="pn-positions"><caption>Errors by card position in a new task, ${p.completed} of ${p.total} histories</caption>
    <thead><tr><th scope="col">Learner</th>${Array.from({ length: n }, (_, i) => `<th scope="col">${i + 1}</th>`).join('')}</tr></thead>
    <tbody>${p.arms.map(a => `<tr class="${a.arm === 'A' ? 'row-a' : ''}"><th scope="row">${ARMS[a.arm].short}</th>${a.positionErrors.map(v => `<td>${v}</td>`).join('')}</tr>`).join('')}</tbody></table>`;
}

const REPORTED = { errors: { A: 373, B: 570, C: 574 } };

function drawPanel(p) {
  $('pn-chart').innerHTML = chart(p) + `<div class="table-wrap research-table">${positionsTable(p)}</div>`;
  $('pn-table').innerHTML = panelTable(p, p.completed === p.total ? REPORTED : null);
  const avg = PANEL.times.length ? PANEL.times.reduce((a, b) => a + b, 0) / PANEL.times.length : 0;
  $('pn-status').innerHTML = p.completed === 0 ? '' :
    `<b>${p.completed} of ${p.total}</b> histories run · <b>${p.matching}</b> match their archived lines` +
    (PANEL.times.length ? ` · ${avg.toFixed(0)} ms per history in this browser` : '') +
    (p.completed < p.total ? ` · <span class="muted">partial results, not an estimate of the final numbers</span>` : '');
  const fin = $('pn-final');
  fin.hidden = p.completed < p.total;
  if (p.completed === p.total) {
    fin.className = `pn-final ${p.reproduced ? 'ok' : 'bad'}`;
    fin.innerHTML = p.reproduced
      ? `<h3>✓ Reproduced byte for byte</h3><p>All 96 summaries match the archive. The SHA-256 of the rerun file is <code>${p.sha256}</code>, the hash the study recorded for <code>runs/confirmation-main/histories.jsonl</code>. The table is the study's result, computed in your browser.</p>`
      : `<h3>✗ Not reproduced</h3><p>SHA-256 <code>${esc(p.sha256)}</code> does not match the study's <code>a06b54bd…</code>. ${p.matching} of 96 lines match.</p>`;
  }
}

async function runPanel() {
  if (PANEL.running) return;
  PANEL.running = true; PANEL.stop = false;
  $('pn-run').hidden = true; $('pn-pause').hidden = false; $('pn-reset').hidden = true;
  let p = engine.progress('confirmation').progress;
  try {
    while (!PANEL.stop && p.completed < p.total) {
      const t0 = performance.now();
      const r = engine.step('confirmation');
      if (!r.ok) throw new Error(r.message);
      PANEL.times.push(performance.now() - t0);
      p = r.progress;
      drawPanel(p);
      await pause();
    }
  } catch (err) {
    $('pn-status').innerHTML = `<span class="bad">The panel stopped: ${esc(err.message)}</span> The histories run so far are kept; you can resume.`;
  } finally {
    PANEL.running = false;
    $('pn-pause').hidden = true;
    $('pn-run').hidden = p.completed === p.total;
    $('pn-run').textContent = 'Resume';
    $('pn-reset').hidden = p.completed === 0;
  }
}

// ---------- Development: when it hurts ----------

// Loading happens once; concurrent callers share the same attempt, and a failed attempt can be retried.
let devLoading = null;
function loadDevelopment() {
  devLoading ??= (async () => {
    $('hu-status').textContent = 'Loading the development round…';
    const [plan, hist] = await Promise.all(['data/round1.json?v=dev', 'data/round1-histories.jsonl?v=dev'].map(fetchText));
    const r = engine.loadDevelopment(plan, hist);
    if (!r.ok) throw new Error(r.message);
    $('hu-history').innerHTML = '<option value="" selected>choose a history</option>' +
      r.histories.map((h, i) => `<option value="${i}">${esc(h.id)} · ${FEATURE[h.axis]} → ${FEATURE[1 - h.axis]}</option>`).join('');
    $('hu-history').disabled = false;
    $('hu-status').textContent = '';
  })().catch(err => { devLoading = null; throw err; });
  return devLoading;
}

const DEV = { running: false };
async function runDevelopment() {
  if (DEV.running) return;
  DEV.running = true;
  $('hu-run').disabled = true;   // before the first await, so a second click cannot start another run
  try {
    await loadDevelopment();
    let r = engine.resetPanel('development');
    if (!r.ok) throw new Error(r.message);
    let p = r.progress;
    $('hu-table').innerHTML = '';
    while (p.completed < p.total) {
      r = engine.step('development');
      if (!r.ok) throw new Error(r.message);
      p = r.progress;
      $('hu-status').innerHTML = `<b>${p.completed} of ${p.total}</b> mismatched histories · <b>${p.matching}</b> match their archived development lines`;
      $('hu-table').innerHTML = devTable(p);
      await pause();
    }
    $('hu-run').textContent = 'Rerun them again';
  } catch (err) {
    $('hu-status').innerHTML = `<span class="bad">The development rerun stopped: ${esc(err.message)}</span> You can try again.`;
    $('hu-run').textContent = 'Try again';
  } finally {
    DEV.running = false;
    $('hu-run').disabled = false;
  }
}

function devTable(p) {
  const ref = { A: '33.59%', B: '16.15%', C: '15.89%' };
  const done = p.completed === p.total;
  return `<table><caption>New-task error when the predictive feature changed${done ? ' · reported in the development decisions in brackets' : ''}</caption>
    <thead><tr><th scope="col">Learner</th><th scope="col">Errors</th><th scope="col">Rate</th></tr></thead>
    <tbody>${p.arms.map(a => `<tr class="${a.arm === 'A' ? 'row-a' : ''}"><th scope="row">${ARMS[a.arm].name}</th><td>${a.errors} / ${a.n}</td>
      <td>${pct(a.errors, a.n)}${done ? ` <span class="muted">[${ref[a.arm]}]</span>` : ''}</td></tr>`).join('')}</tbody></table>
    ${done ? `<p class="small">${p.reproduced ? '✓ All 12 lines match the archived development run.' : '✗ Not every line matches the archive.'} Here the byte learned in practice points at the wrong feature, so A trusts the wrong forecast until the new task's votes outweigh it.</p>` : ''}`;
}

// ---------- Start ----------

async function fetchText(url) {
  const r = await fetch(url);
  if (!r.ok) throw new Error(`Could not load ${url} (${r.status}).`);
  return r.text();
}

function openHistory(panel, position, label) {
  const t0 = performance.now();
  const r = engine.detail(panel, position);
  if (!r.ok) { $('st-history-note').textContent = r.message; return; }
  show(r.detail, `${label} · computed in ${Math.round(performance.now() - t0)} ms`, panel);
  document.getElementById('history').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
}

function randomSeed() {
  const b = new Uint8Array(16);
  crypto.getRandomValues(b);
  return [...b].map(x => x.toString(16).padStart(2, '0')).join('');
}

function bind() {
  $('st-first').onclick = () => { stopPlay(); go(0); };
  $('st-prev').onclick = () => { stopPlay(); go(S.pos - 1); };
  $('st-next').onclick = () => { stopPlay(); go(S.pos + 1); };
  $('st-last').onclick = () => { stopPlay(); go(S.frames.length - 1); };
  $('st-play').onclick = play;
  $('st-range').oninput = e => { stopPlay(); go(Number(e.target.value)); };
  $('st-diverge').onclick = () => {
    stopPlay();
    const i = nextDivergence();
    if (i < 0) { $('st-count').textContent = 'A and B never disagree in this history'; return; }
    go(i);
  };
  $('st-stage').addEventListener('click', e => { if (e.target.closest('[data-why]')) openWhy(); });
  // Opening the summary directly loads the current pair too, never a replay left from another card.
  $('st-why').addEventListener('toggle', () => { if ($('st-why').open && S.whyKey !== whyKey()) openWhy({ scroll: false }); });
  $('st-history').onchange = e => openHistory('confirmation', Number(e.target.value), `Confirmation history ${e.target.selectedOptions[0].dataset.id}`);
  document.addEventListener('keydown', e => {
    if (e.target.closest('input, select, textarea, .mx-player')) return;
    if (!document.getElementById('history').contains(document.activeElement) && document.activeElement !== document.body) return;
    if (e.key === 'ArrowRight') { stopPlay(); go(S.pos + 1); e.preventDefault(); }
    if (e.key === 'ArrowLeft') { stopPlay(); go(S.pos - 1); e.preventDefault(); }
  });

  $('pn-run').onclick = runPanel;
  $('pn-pause').onclick = () => { PANEL.stop = true; };
  $('pn-reset').onclick = () => {
    const r = engine.resetPanel('confirmation');
    PANEL.times = [];
    $('pn-run').textContent = 'Run all 96 histories';
    $('pn-reset').hidden = true; $('pn-run').hidden = false;
    drawPanel(r.progress);
  };

  $('fr-seed').value = randomSeed();
  $('fr-random').onclick = () => { $('fr-seed').value = randomSeed(); };
  $('fr-form').onsubmit = e => {
    e.preventDefault();
    const seed = $('fr-seed').value.trim();
    const t0 = performance.now();
    const r = engine.fresh(seed, Number($('fr-axis').value), $('fr-mismatch').checked);
    if (!r.ok) { alertIn($('fr-form'), r.message); return; }
    show(r.detail, `Your seed “${seed.length > 24 ? seed.slice(0, 24) + '…' : seed}” · computed in ${Math.round(performance.now() - t0)} ms`, 'visitor');
    $('st-history').value = '';
    document.getElementById('history').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
  };

  $('hu-run').onclick = runDevelopment;
  $('hu-history').onchange = async e => {
    if (e.target.value === '') return;
    openHistory('development', Number(e.target.value), `Development history ${e.target.selectedOptions[0].textContent.split(' ')[0]}`);
    $('st-history').value = '';
  };
}

function alertIn(form, message) {
  let p = form.querySelector('.notice');
  if (!p) { p = document.createElement('p'); p.className = 'notice'; form.append(p); }
  p.textContent = message;
}

async function start() {
  bind();
  try {
    const [e, plan, hist] = await Promise.all([startStudyEngine(), fetchText('data/confirmation-v1.json?v=dev'), fetchText('data/confirmation-histories.jsonl?v=dev')]);
    engine = e;
    const r = engine.loadConfirmation(plan, hist);
    if (!r.ok) throw new Error(r.message);
    $('st-history').innerHTML = r.histories.map((h, i) =>
      `<option value="${i}" data-id="${esc(h.id.slice(-3))}">${esc(h.id.slice(-3))} · ${FEATURE[h.axis]} predicts</option>`).join('');
    $('st-history').insertAdjacentHTML('beforeend', '<option value="" hidden>your seed or a development history</option>');
    $('st-status').textContent = 'Frozen learner live · plan and archive verified';
    $('st-status').classList.add('live');
    for (const id of ['st-history', 'pn-run', 'fr-run', 'hu-run']) $(id).disabled = false;
    // History 002: shape predicts, the stratum where the learned byte matters from the second card.
    $('st-history').value = '1';
    openHistory('confirmation', 1, 'Confirmation history 002');
    window.scrollTo(0, 0);
    drawPanel(engine.progress('confirmation').progress);
  } catch (err) {
    $('st-status').textContent = 'The machine could not start';
    $('st-status').classList.add('failed');
    const f = $('st-failed');
    f.hidden = false;
    f.textContent = `The study cannot run here: ${err.message} The published results are in the full report linked at the bottom.`;
  }
}

start();
