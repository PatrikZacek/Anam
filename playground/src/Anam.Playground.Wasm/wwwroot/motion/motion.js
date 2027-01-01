// Motion Lab, lesson 1. The C# side owns the machines, the physics and the scoring. This module asks for moves,
// draws the recorded poses and schedules training batches. It never works out a command or a hit itself.
import { startMotionEngine } from '../engine.js?v=dev';
import { Robot } from './robot.js?v=dev';

const $ = id => document.getElementById(id);
const DATA = { '01': 'data/six-01.json?v=dev', '08': 'data/six-08.json?v=dev' };
const SLOW = 2;            // one second of motion takes two on screen
const LAST = 3;            // the fully trained machine
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
const num = n => n.toLocaleString('en-US');
const bytes = hex => hex.match(/../g).join(' ');
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const WHEN = ['Before practice', 'After moves 1–2', 'After moves 1–4', 'After moves 1–6'];

const S = {
  api: null, start: null, step: 'first', move: 0, guess: null,
  shown: { with: null, without: null }, side: 'without', normal: [],
  time: 20, playing: 0, point: 0, pick: 0, load: 0, run: 0, rate: null,
};

// ── Stages ───────────────────────────────────────────────────────────────────────────────────────────────

function stage(el, label) {
  const bot = new Robot(label);
  el.innerHTML = '<figcaption><b></b><span class="mo-label"></span></figcaption><div class="mo-view"></div><div class="mo-sources"></div><p class="mo-result"></p>';
  el.querySelector('.mo-view').append(bot.svg);
  const part = c => el.querySelector(c);
  return { el, bot, title: part('b'), label: part('.mo-label'), sources: part('.mo-sources'), result: part('.mo-result') };
}
const view = { with: stage($('mo-with'), 'Robot using memory'), without: stage($('mo-without'), 'Robot with memory skipped'), then: stage($('mo-then'), 'Robot at an earlier point in training') };

const where = h => {
  const dx = h.landed.x - h.target.x, dy = h.landed.y - h.target.y;
  if (!dx && !dy) return 'exactly on target';
  return [dx && `${Math.abs(dx)} cm ${dx < 0 ? 'left' : 'right'}`, dy && `${Math.abs(dy)} cm ${dy < 0 ? 'low' : 'high'}`].filter(Boolean).join(', ');
};
const sentence = p => `Left hand ${p.left.hit ? 'on target' : 'missed'} (${where(p.left)}). Right hand ${p.right.hit ? 'on target' : 'missed'} (${where(p.right)}).`;
const verdict = p => p.hit ? `Move ${p.move + 1} works.`
  : p.looksLikeMove != null ? `Asked for move ${p.move + 1}, did move ${p.looksLikeMove + 1}.`
  : `Move ${p.move + 1} missed.`;

function sources(p) {
  return ['left', 'right'].map((side, hand) => {
    const h = p[side], from = h.source === 'memory';
    return `<span class="mo-source ${h.source} a${hand}"><i aria-hidden="true">${hand ? '◆' : '●'}</i> ${side === 'left' ? 'Left' : 'Right'} arm <b>${from ? 'from memory' : 'from its joints'}</b> <code>${bytes(h.command)}</code></span>`;
  }).join('');
}

function put(v, p, title, label) {
  v.title.textContent = title;
  v.label.innerHTML = label;
  v.bot.aim(S.start.targets[p.move]);
  v.bot.outline(null);
  v.bot.at(p.frames, 0);
  v.sources.innerHTML = sources(p);
  v.result.textContent = '';
  v.result.className = 'mo-result';
}
function settle(v, p) {
  const other = !p.hit && p.looksLikeMove != null ? S.normal[p.looksLikeMove] : null;
  if (p.bypassed && other) v.bot.outline(other.frames[20]);
  v.result.innerHTML = `<b>${esc(verdict(p))}</b> <span>${esc(sentence(p))}</span>`;
  v.result.className = 'mo-result ' + (p.hit ? 'right' : 'wrong');
}

const pairs = () => ['with', 'without'].filter(k => S.shown[k]).map(k => [view[k], S.shown[k]]);

function seek(t) {
  S.time = t;
  for (const [v, p] of pairs()) v.bot.at(p.frames, t);
  $('mo-time').value = Math.round(t);
  $('mo-clock').textContent = (t / 20).toFixed(2) + ' s';
}
function finish() {
  cancelAnimationFrame(S.playing);
  S.playing = 0;
  seek(20);
  for (const [v, p] of pairs()) settle(v, p);
  $('mo-play').textContent = 'Replay';
  controls();
}
function play(from = 0) {
  cancelAnimationFrame(S.playing);
  S.playing = 0;
  if (reduced.matches) return finish();
  $('mo-play').textContent = 'Pause';
  const began = performance.now() - from * 50 * SLOW;
  const tick = now => {
    const t = Math.max(0, (now - began) / (50 * SLOW));
    if (t >= 20) return finish();
    seek(t);
    S.playing = requestAnimationFrame(tick);
  };
  S.playing = requestAnimationFrame(tick);
  controls();
}

// ── Asking for moves ─────────────────────────────────────────────────────────────────────────────────────

function check(res) {
  if (res.ok) return res;
  fail(res.message);
  throw new Error(res.message);
}
const probe = (point, move, bypass) => {
  const p = check(S.api.sixProbe(point, move, bypass)).probe;
  if (!p.stateUnchanged) { fail('The recorded machine changed during a test, so the result is not shown.'); throw new Error('state'); }
  return p;
};
const label = (kind, text) => `<span class="badge ${kind === 'Your test' ? 'guided' : 'published'}">${kind}</span> ${text}`;
const origin = point => `ANAM-040 · with memory · start ${S.start.id} · ${point ? `after ${num(S.start.stages[point].trials)} trials` : 'before practice'}`;

function ask(move, bypass) {
  if (!S.start) return;
  S.move = move;
  S.shown.with = S.normal[move];
  S.shown.without = bypass ? probe(LAST, move, true) : null;
  S.side = bypass ? 'without' : 'with';
  put(view.with, S.shown.with, 'With memory', label('Recorded run', origin(LAST)));
  if (bypass) put(view.without, S.shown.without, 'Memory skipped', label('Your test', 'Same robot, same request. Only the memory is skipped, for this one answer.'));
  for (const b of $('mo-moves').children) b.setAttribute('aria-pressed', String(Number(b.dataset.move) === move));
  panels();
  play();
}

function panels() {
  const two = !!S.shown.without;
  $('mo-without').hidden = !two;
  $('mo-tabs').hidden = !two;
  $('mo-stages').classList.toggle('two', two);
  $('mo-stages').dataset.side = two ? S.side : 'with';
  for (const b of $('mo-tabs').children) b.setAttribute('aria-pressed', String(b.dataset.side === S.side));
}

const actions = {
  first: () => { S.step = 'skip'; ask(0, false); },
  skip: () => { S.step = 'again'; ask(S.move, true); },
  again: () => { S.step = 'free'; ask(S.move, false); },
  free: () => { $('mo-all-box').open = true; runAll(); $('mo-all-box').scrollIntoView({ block: 'start' }); },
};

function controls() {
  const busy = !!S.playing, n = S.move + 1, main = $('mo-main'), w = S.shown.without;
  const text = { first: 'Try move 1', skip: 'Skip memory once', again: 'Use memory again', free: 'Try all six' }[S.step];
  main.textContent = text;
  // Kept focusable while the robot moves, so a keyboard user does not lose their place.
  main.disabled = !S.start;
  main.setAttribute('aria-disabled', String(busy));
  $('mo-skip').hidden = S.step !== 'free';
  $('mo-skip').disabled = busy;
  $('mo-guess').hidden = S.step !== 'skip' || busy;
  let say = '';
  if (busy) say = w ? 'Same robot, same request. Memory is skipped this once.' : `Move ${n}, please.`;
  else if (S.step === 'first') say = 'This robot has finished training. Every move was practiced, the first pair first.';
  else if (S.step === 'skip') say = `${S.shown.with.hit ? 'Both hands hit' : 'It missed'}, and ${S.shown.with.left.source === 'memory' && S.shown.with.right.source === 'memory' ? 'both arms got their command from memory' : 'the strip shows where each command came from'}. Skip memory for one try. Which move will come out instead?`;
  else if (S.step === 'again') {
    const got = w.hit ? `Move ${n} still works. These joints happen to hold it.`
      : w.looksLikeMove != null ? `It did move ${w.looksLikeMove + 1}. ${n % 2 ? 'Moves 1, 3 and 5' : 'Moves 2, 4 and 6'} share one position in every joint, and move ${w.looksLikeMove + 1} was the last to claim it.`
      : 'It missed, and the landing matches none of the six moves. The shared position holds something else now.';
    const real = w.hit ? n - 1 : w.looksLikeMove ?? -1;
    say = got + (S.guess == null ? '' : S.guess === real ? ' You called it.' : ' Not what you guessed.');
  } else if (w) say = `${verdict(w)} ${w.hit ? 'Its joints hold this one themselves.' : 'Its joints no longer hold this one.'}`;
  else say = `Move ${n} is ${S.shown.with.hit ? 'back' : 'asked again'}. No practice, no feedback. The command was in memory the whole time. Ask for any move, or skip memory again.`;
  $('mo-say').textContent = say;
}

function moves() {
  const box = $('mo-moves');
  box.replaceChildren(...S.normal.map((p, move) => {
    const b = document.createElement('button');
    b.type = 'button';
    b.dataset.move = move;
    b.setAttribute('aria-pressed', 'false');
    b.setAttribute('aria-label', `Ask for move ${move + 1}`);
    const bot = new Robot('', { small: true });
    bot.svg.setAttribute('aria-hidden', 'true');
    bot.pose(p.frames[20]);
    b.append(bot.svg, Object.assign(document.createElement('span'), { textContent: move + 1 }));
    b.onclick = () => { S.step = S.step === 'first' || S.step === 'skip' ? 'skip' : 'free'; ask(move, false); };
    return b;
  }));
  $('mo-guess').replaceChildren(Object.assign(document.createElement('span'), { className: 'small muted', textContent: 'Your guess, if you like:' }),
    ...[0, 1, 2, 3, 4, 5, -1].map(g => {
      const b = Object.assign(document.createElement('button'), { type: 'button', className: 'chip', textContent: g < 0 ? 'None of them' : g + 1 });
      if (g >= 0) b.setAttribute('aria-label', `Move ${g + 1}`);
      b.setAttribute('aria-pressed', 'false');
      b.onclick = () => {
        S.guess = S.guess === g ? null : g;
        for (const c of $('mo-guess').querySelectorAll('button')) { const on = c === b && S.guess != null; c.classList.toggle('on', on); c.setAttribute('aria-pressed', String(on)); }
      };
      return b;
    }));
}

function runAll() {
  if (!S.start) return;
  const rows = [0, 1, 2, 3, 4, 5].map(m => [S.normal[m], probe(LAST, m, true)]);
  const cell = p => `<td class="${p.hit ? 'right' : 'wrong'}"><b>${p.hit ? 'Hit' : p.looksLikeMove != null ? `Did move ${p.looksLikeMove + 1}` : 'Missed'}</b> <code>${bytes(p.command)}</code></td>`;
  $('mo-all-body').innerHTML = `<table class="mo-table"><thead><tr><th scope="col">Request</th><th scope="col">With memory</th><th scope="col">Memory skipped</th><th></th></tr></thead><tbody>${
    rows.map(([a, b]) => `<tr><th scope="row">Move ${a.move + 1} <span class="muted small">${a.move % 2 ? 'even' : 'odd'}</span></th>${cell(a)}${cell(b)}<td><button class="text-btn" type="button" data-show="${a.move}" aria-label="Show both attempts at move ${a.move + 1}">Show</button></td></tr>`).join('')
  }</tbody></table><p class="small muted">Bytes are the commands for the left shoulder, left elbow, right shoulder and right elbow. ${rows.filter(r => r[0].hit).length} of 6 with memory, ${rows.filter(r => r[1].hit).length} of 6 without.</p>`;
}

// ── How did it get there ─────────────────────────────────────────────────────────────────────────────────

function how() {
  if (!S.start) return;
  const st = S.start.stages[S.point], before = S.start.stages[S.point - 1], p = probe(S.point, S.pick, false), own = probe(S.point, S.pick, true);
  for (const b of $('mo-points').children) b.setAttribute('aria-pressed', String(Number(b.dataset.point) === S.point));
  for (const b of $('mo-pick').querySelectorAll('button')) b.setAttribute('aria-pressed', String(Number(b.dataset.move) === S.pick));
  put(view.then, p, `Asked for move ${S.pick + 1}`, label('Recorded run', origin(S.point)));
  view.then.bot.at(p.frames, 20);
  settle(view.then, p);
  const arm = (side, name) => p[side].source === 'memory'
    ? `<b>${name} arm:</b> memory supplies <code>${bytes(p[side].command)}</code>. ${own[side].command === p[side].command ? 'Its joints hold the same bytes, for now.' : `Its joints would send <code>${bytes(own[side].command)}</code>.`}`
    : `<b>${name} arm:</b> memory has nothing to offer yet, so its joints send <code>${bytes(p[side].command)}</code>.`;
  const practiced = S.pick < st.practiced;
  $('mo-who').innerHTML = `<p>${arm('left', 'Left')}</p><p>${arm('right', 'Right')}</p>` +
    `<p class="mo-known">${st.practiced ? 'Practiced so far:' : 'Nothing practiced yet.'} ${st.known.slice(0, st.practiced).map((k, i) => `<span class="${k ? 'yes' : 'no'}">${i + 1} ${k ? '✓' : '✗'}</span>`).join(' ')}</p>` +
    (practiced || !st.practiced ? '' : `<p class="small muted">Move ${S.pick + 1} has not been practiced at this point.</p>`);
  const slot = (now, old) => `<td><code class="${old && old !== now ? 'changed' : ''}">${now}</code></td>`;
  $('mo-joints').innerHTML = `<thead><tr><th scope="col">Joint</th><th scope="col">Position for 1, 3, 5</th><th scope="col">Position for 2, 4, 6</th></tr></thead><tbody>${
    st.joints.map((j, i) => `<tr><th scope="row">${esc(j.name)}</th>${slot(j.odd, before?.joints[i].odd)}${slot(j.even, before?.joints[i].even)}</tr>`).join('')}</tbody>`;
}
function howButtons() {
  const chip = (text, data, value, run) => {
    const b = Object.assign(document.createElement('button'), { type: 'button', className: data === 'move' ? 'chip' : '', innerHTML: text });
    b.dataset[data] = value;
    b.onclick = () => { run(); how(); };
    return b;
  };
  $('mo-points').replaceChildren(...S.start.stages.map((s, i) => chip(`${WHEN[i]}<small>${s.trials ? num(s.trials) + ' trials' : 'random commands'}</small>`, 'point', i, () => { S.point = i; })));
  $('mo-pick').replaceChildren(Object.assign(document.createElement('span'), { className: 'small muted', textContent: 'Ask for move' }),
    ...[0, 1, 2, 3, 4, 5].map(m => { const b = chip(String(m + 1), 'move', m, () => { S.pick = m; }); b.setAttribute('aria-label', `Move ${m + 1}`); return b; }));
}

// ── Live training ────────────────────────────────────────────────────────────────────────────────────────

const PHASE = ['moves 1 and 2', 'moves 1 to 4', 'moves 1 to 6'];
let training = null;

function chart(t) {
  const W = 320, H = 110, n = 48, x = i => 34 + (i + 1) * (W - 44) / n, y = v => 10 + (100 - v) * (H - 30) / 100;
  const line = (b, c) => b.length ? `<polyline class="${c}" points="${b.map((v, i) => `${x(i).toFixed(1)},${y(v).toFixed(1)}`).join(' ')}"/><circle class="${c}" cx="${x(b.length - 1)}" cy="${y(b.at(-1))}" r="3"/>` : '';
  return `<svg class="mo-chart" viewBox="0 0 ${W} ${H}" role="img" aria-label="Share of practice attempts where both hands hit, in blocks of 384 trials. With memory ${t.withMemory.blocks.at(-1) ?? 0} percent in the last full block, without memory ${t.withoutMemory.blocks.at(-1) ?? 0} percent.">
    ${[0, 50, 100].map(v => `<line x1="34" x2="${W - 10}" y1="${y(v)}" y2="${y(v)}"/><text x="30" y="${y(v) + 3}" text-anchor="end">${v}%</text>`).join('')}
    ${[7.5, 23.5].map((i, k) => `<line class="split" x1="${x(i - .5)}" x2="${x(i - .5)}" y1="6" y2="${H - 20}"/><text x="${x(i - .5) + 3}" y="${H - 7}">${k ? 'moves 5, 6 join' : '3, 4 join'}</text>`).join('')}
    ${line(t.withoutMemory.blocks, 'without')}${line(t.withMemory.blocks, 'with')}</svg>`;
}
function trainView() {
  const t = training;
  if (!t) { $('mo-train-body').innerHTML = ''; return; }
  const row = (name, c, s) => `<tr><th scope="row"><i class="key ${c}" aria-hidden="true"></i>${name}</th><td>${s.window ? Math.round(100 * s.hits / s.window) + '%' : '–'}</td><td>${s.known == null ? 'Exam at the end' : `<b>${s.known} of ${t.of}</b>`}</td></tr>`;
  const done = t.trial - t.phaseStart, size = t.phaseEnd - t.phaseStart;
  const match = t.phaseDone ? (t.withMemory.matchesRecord && t.withoutMemory.matchesRecord ? 'Both exams equal the recorded ones, byte for byte.' : 'These exams differ from the recorded ones. Please report this.') : '';
  $('mo-train-body').innerHTML = `<p class="small"><span class="badge guided">Live run</span> Start ${S.start.id}, practicing ${PHASE[t.phase]}: trial ${num(t.trial)} of ${num(t.phaseEnd)}</p>
    <progress max="${size}" value="${done}" aria-label="Progress of this part"></progress>
    <div class="mo-train"><div class="mo-scroll"><table class="mo-table"><thead><tr><th></th><th scope="col">Hits in the last ${t.withMemory.window} practice trials</th><th scope="col">Moves known, learning off</th></tr></thead><tbody>${row('With memory', 'with', t.withMemory)}${row('No memory, ever', 'without', t.withoutMemory)}</tbody></table></div>${chart(t)}</div><p class="small">${match}</p>`;
}
function trainControls(running) {
  const t = training, b = $('mo-train');
  b.hidden = running;
  $('mo-stop').hidden = !running;
  b.disabled = !S.start;
  b.textContent = !t || t.finished ? (t ? 'Train again from the beginning' : 'Train on moves 1 and 2') : t.phaseDone ? `Continue with ${PHASE[t.phase + 1]}` : 'Keep going';
}
async function train() {
  const run = ++S.run;
  if (!training || training.finished) training = check(S.api.sixTrainStart()).training;
  trainControls(true);
  const from = training.trial, began = performance.now();
  do {
    training = check(S.api.sixTrain(40)).training;
    trainView();
    const rate = (training.trial - from) / (performance.now() - began), left = training.phaseDone ? 0 : (training.phaseEnd - training.trial) / rate / 1000;
    $('mo-train-note').textContent = left > 1 ? `About ${left < 90 ? Math.ceil(left) + ' seconds' : Math.ceil(left / 60) + ' minutes'} left for this part. The finished robot above is already trained, so you can stop any time.` : '';
    await new Promise(r => setTimeout(r));
    if (run !== S.run) return;
  } while (!training.phaseDone);
  $('mo-train-note').textContent = training.finished ? 'Training is complete.' : 'This part is complete.';
  trainControls(false);
}
function stop(message) {
  S.run++;
  $('mo-train-note').textContent = message;
  trainControls(false);
}

// ── Loading ──────────────────────────────────────────────────────────────────────────────────────────────

function fail(message) {
  $('mo-failed-text').textContent = message;
  $('mo-failed').hidden = !message;
}
async function open(id) {
  const load = ++S.load;
  S.run++;
  cancelAnimationFrame(S.playing);
  S.playing = 0;
  S.start = null;
  $('mo-lab').setAttribute('aria-busy', 'true');
  $('mo-main').disabled = $('mo-train').disabled = true;
  const answer = await fetch(new URL(DATA[id], import.meta.url));
  if (!answer.ok) throw new Error('The recorded example could not be downloaded.');
  const file = await answer.text();
  if (load !== S.load) return;
  const res = S.api.sixOpen(id, file);
  if (!res.ok) throw new Error(res.message);
  S.start = res.start;
  Object.assign(S, { step: 'first', move: 0, guess: null, point: 0, pick: 0 });
  training = null;
  S.normal = [0, 1, 2, 3, 4, 5].map(m => probe(LAST, m, false));
  S.shown = { with: S.normal[0], without: null };
  put(view.with, S.normal[0], 'A trained robot', label('Recorded run', origin(LAST)));
  view.with.sources.textContent = ''; // where the commands come from is the first answer, not the first picture
  $('mo-all-body').innerHTML = '';
  moves();
  panels();
  seek(0);
  howButtons();
  how();
  trainView();
  trainControls(false);
  $('mo-train-note').textContent = '';
  controls();
  $('mo-lab').removeAttribute('aria-busy');
  $('mo-start').value = id;
}
async function begin(id = $('mo-start').value) {
  fail('');
  const status = $('mo-status');
  try {
    S.api ??= await startMotionEngine();
    await open(id);
    status.textContent = 'Running in your browser';
    status.className = 'runtime live';
  } catch (e) {
    console.error(e);
    status.textContent = 'Not running';
    status.className = 'runtime failed';
    $('mo-say').textContent = 'The robot is not available right now.';
    fail(/recorded|download/i.test(e.message) ? e.message : 'The machine could not start. Check your connection and try again.');
  }
}

$('mo-retry').onclick = () => S.api ? begin() : location.reload();
$('mo-main').onclick = () => { if (!S.playing) actions[S.step](); };
$('mo-skip').onclick = () => ask(S.move, true);
$('mo-all').onclick = runAll;
$('mo-all-body').onclick = e => {
  const b = e.target.closest('[data-show]');
  if (!b) return;
  S.step = 'free';
  ask(Number(b.dataset.show), true);
  $('mo-moves').scrollIntoView({ block: 'start' });
};
$('mo-tabs').onclick = e => { const b = e.target.closest('button'); if (b) { S.side = b.dataset.side; panels(); } };
$('mo-play').onclick = () => {
  if (!S.start) return;
  if (S.playing) { cancelAnimationFrame(S.playing); S.playing = 0; $('mo-play').textContent = 'Play'; seek(Math.round(S.time)); controls(); }
  else { for (const [v] of pairs()) v.bot.outline(null); play(S.time < 20 ? S.time : 0); }
};
const hold = t => {
  if (!S.start) return;
  cancelAnimationFrame(S.playing);
  S.playing = 0;
  if (t >= 20 && S.step !== 'first') return finish();
  seek(Math.max(0, Math.min(20, t)));
  for (const [v] of pairs()) v.bot.outline(null);
  $('mo-play').textContent = 'Play';
  controls();
};
$('mo-back').onclick = () => hold(Math.ceil(S.time) - 1);
$('mo-next').onclick = () => hold(Math.floor(S.time) + 1);
$('mo-time').oninput = e => hold(Number(e.target.value));
$('mo-train').onclick = () => train().catch(e => { console.error(e); stop('The run stopped because of an error.'); });
$('mo-stop').onclick = () => stop(`Stopped at trial ${num(training.trial)}. It was not finished. The robot above is the recorded one.`);
$('mo-start').onchange = async e => { await begin(e.target.value); $('moves').scrollIntoView({ block: 'start' }); };

begin();
