// Teach Anam to Draw. The C# side owns the network, the verdicts and every piece of evidence.
// This module owns the draft drawing, the selection and the presentation. It only ever sends a
// submitted picture or a verdict, and it never sends one while an explanation is playing.
import { startDrawingEngine } from '../engine.js?v=dev';

const $ = id => document.getElementById(id);
const COLOR = ['off', 'red', 'yellow', 'green'];
const COLOR_GLYPH = ['', 'R', 'Y', 'G'];
const reduced = matchMedia('(prefers-reduced-motion: reduce)');

const S = {
  api: null, view: null, listing: [], heart: '', smile: '',
  side: 8, draft: [], paint: 1, cursor: 0, boardCursor: 9, pinTarget: 'a',
  pins: { a: 9, b: 18 },
  round: 0,                 // 0 = the latest round
  follow: null, stage: 0, stages: [], timer: null, paused: false,
  prediction: null, predictRound: 0,
  busy: false, generation: 0,
  insideWhich: 'a', insideRun: 'live', insideRound: 0,
  comparison: null, bench: null,
};

const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const P = () => S.side * S.side;
const cellName = i => {
  const x = i % S.side, y = Math.floor(i / S.side);
  const col = x < 26 ? String.fromCharCode(65 + x) : 'A' + String.fromCharCode(65 + x - 26);
  return col + (y + 1);
};
const dot = c => c == null ? '<span class="dot none" aria-hidden="true"></span>' : `<span class="dot c${c}" aria-hidden="true"></span>`;
const named = c => c == null ? 'nothing' : COLOR[c];
const animate = () => $('dr-motion').checked && !reduced.matches;

function fail(message) {
  const n = $('dr-failed');
  n.textContent = message;
  n.hidden = !message;
}

function check(res) {
  if (res.ok) { fail(''); return res; }
  if (res.code === 'fault') fail(`The machine stopped: ${res.message} Reload the page to start a fresh one.`);
  else fail(res.message);
  return null;
}

// ── Boards ───────────────────────────────────────────────────────────────────────────────────────────────

function buildGrid(el, kind) {
  el.innerHTML = '';
  el.className = `dr-grid ${kind} size-${S.side}`;
  el.style.gridTemplateColumns = `repeat(${S.side}, minmax(0, 1fr))`;
  const frag = document.createDocumentFragment();
  for (let i = 0; i < P(); i++) {
    const c = document.createElement('div');
    c.className = 'dr-cell';
    c.dataset.i = i;
    c.setAttribute('role', 'gridcell');
    frag.appendChild(c);
  }
  el.appendChild(frag);
  el.tabIndex = 0;
}

function paintDraft() {
  const cells = $('dr-draft').children;
  for (let i = 0; i < cells.length; i++) {
    const c = S.draft[i];
    const cell = cells[i];
    cell.className = `dr-cell c${c}` + (i === S.cursor ? ' cursor' : '') + pinClass(i);
    cell.textContent = S.side === 8 ? COLOR_GLYPH[c] : '';
    cell.setAttribute('aria-label', `${cellName(i)}, ${COLOR[c]}`);
    addPinTag(cell, i);
  }
  $('dr-draft').setAttribute('aria-activedescendant', '');
  const lesson = S.view?.lesson;
  const same = lesson && lesson.reference === S.draft.join('');
  $('dr-draft-state').textContent = !lesson ? 'A draft. Anam has not seen it.'
    : same ? `Shown to Anam in lesson ${lesson.number}. Editing it starts a new draft.`
    : 'A new draft. Anam is still working on the picture you showed.';
  $('dr-back').hidden = !lesson || same;
}

function pinClass(i) { return (i === S.pins.a ? ' pin-a' : '') + (i === S.pins.b ? ' pin-b' : ''); }
function addPinTag(cell, i) {
  if (i === S.pins.a || i === S.pins.b) {
    const t = document.createElement('span');
    t.className = 'pin-tag';
    t.textContent = i === S.pins.a ? '1' : '2';
    cell.appendChild(t);
  }
}

function boardAtRound(n) {
  // The board after round n, from the lessons' attempts; a Right round leaves the board as it was.
  const untouched = '-'.repeat(P());
  if (!S.view || n <= 0) return untouched;
  let best = 0, board = untouched;
  for (const l of S.view.lessons) for (const a of l.attempts) if (a.round <= n && a.round > best) { best = a.round; board = a.board; }
  return board;
}

function referenceAtRound(n) {
  let ref = null;
  for (const l of S.view?.lessons ?? []) if (l.attempts[0].round <= n) ref = l.reference;
  return ref;
}

function paintBoard(board, reference) {
  const cells = $('dr-board').children;
  for (let i = 0; i < cells.length; i++) {
    const ch = board[i];
    const cell = cells[i];
    const untouched = ch === '-';
    const c = untouched ? null : Number(ch);
    const miss = reference && !untouched && Number(reference[i]) !== c;
    cell.className = 'dr-cell ' + (untouched ? 'untouched' : `c${c}`) + (miss ? ' miss' : '') + (i === S.boardCursor ? ' cursor' : '') + pinClass(i);
    cell.textContent = S.side === 8 && !untouched ? COLOR_GLYPH[c] : '';
    cell.setAttribute('aria-label', `${cellName(i)}, ` + (untouched ? 'never lit' : `shows ${COLOR[c]}`) + (reference ? `, wanted ${COLOR[Number(reference[i])]}` : '') + (miss ? ', not matching' : ''));
    addPinTag(cell, i);
  }
  const untouchedAll = board === '-'.repeat(P());
  if (untouchedAll) {
    $('dr-board-state').textContent = 'Untouched. No light has run yet.';
    $('dr-score').textContent = '';
  } else if (reference) {
    let m = 0;
    for (let i = 0; i < P(); i++) if (board[i] !== '-' && board[i] === reference[i]) m++;
    $('dr-board-state').textContent = m === P() ? 'Every light matches your picture.' : 'Rings mark lights that do not match your picture.';
    $('dr-score').textContent = `${m} of ${P()} lights match`;
  } else {
    $('dr-board-state').textContent = 'Lit by the machine.';
    $('dr-score').textContent = '';
  }
}

// ── Drawing ──────────────────────────────────────────────────────────────────────────────────────────────

function setPaint(c) {
  S.paint = c;
  for (const b of $('dr-palette').children) b.setAttribute('aria-checked', String(Number(b.dataset.c) === c));
}

function buildPalette() {
  $('dr-palette').innerHTML = COLOR.map((name, c) =>
    `<button class="dr-swatch" type="button" role="radio" data-c="${c}" aria-checked="${c === S.paint}">${dot(c)}${name}</button>`).join('');
  for (const b of $('dr-palette').children) b.addEventListener('click', () => setPaint(Number(b.dataset.c)));
}

function paintAt(i) {
  if (i == null || i < 0 || i >= P() || S.draft[i] === S.paint) return;
  S.draft[i] = S.paint;
  paintDraft();
}

function cellFromPoint(x, y, grid) {
  const el = document.elementFromPoint(x, y);
  const cell = el?.closest?.('.dr-cell');
  return cell && grid.contains(cell) ? Number(cell.dataset.i) : null;
}

function wireDraft() {
  const grid = $('dr-draft');
  let drawing = false, last = null;
  grid.addEventListener('pointerdown', e => {
    drawing = true;
    grid.setPointerCapture(e.pointerId);
    const i = cellFromPoint(e.clientX, e.clientY, grid);
    if (i != null) { S.cursor = i; paintAt(i); }
    last = i;
  });
  // A fast stroke skips cells between two pointer events, so paint the straight line between them.
  grid.addEventListener('pointermove', e => {
    if (!drawing) return;
    const i = cellFromPoint(e.clientX, e.clientY, grid);
    if (i == null || i === last) return;
    if (last == null) paintAt(i); else for (const k of line(last, i)) paintAt(k);
    last = i;
  });
  const stop = () => { drawing = false; last = null; };
  grid.addEventListener('pointerup', stop);
  grid.addEventListener('pointercancel', stop);
  grid.addEventListener('keydown', e => {
    const moved = move(S.cursor, e.key);
    if (moved != null) { S.cursor = moved; paintDraft(); e.preventDefault(); return; }
    if (e.key === ' ' || e.key === 'Enter') { paintAt(S.cursor); e.preventDefault(); return; }
    if (/^[0-3]$/.test(e.key)) { setPaint(Number(e.key)); e.preventDefault(); }
  });
}

function line(from, to) {
  let x0 = from % S.side, y0 = Math.floor(from / S.side);
  const x1 = to % S.side, y1 = Math.floor(to / S.side);
  const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1;
  let err = dx + dy;
  const cells = [];
  for (;;) {
    cells.push(y0 * S.side + x0);
    if (x0 === x1 && y0 === y1) return cells;
    const e2 = 2 * err;
    if (e2 >= dy) { err += dy; x0 += sx; }
    if (e2 <= dx) { err += dx; y0 += sy; }
  }
}

function move(i, key) {
  const x = i % S.side, y = Math.floor(i / S.side);
  if (key === 'ArrowLeft' && x > 0) return i - 1;
  if (key === 'ArrowRight' && x < S.side - 1) return i + 1;
  if (key === 'ArrowUp' && y > 0) return i - S.side;
  if (key === 'ArrowDown' && y < S.side - 1) return i + S.side;
  if (key === 'Home') return y * S.side;
  if (key === 'End') return y * S.side + S.side - 1;
  return null;
}

function wireBoard() {
  const grid = $('dr-board');
  grid.addEventListener('click', e => {
    const cell = e.target.closest('.dr-cell');
    if (!cell) return;
    const i = Number(cell.dataset.i);
    S.boardCursor = i;
    // A plain tap moves the light chosen below the board, so touch alone can set both lights. Shift-click moves light 2.
    pin(e.shiftKey ? 'b' : S.pinTarget, i);
  });
  grid.addEventListener('keydown', e => {
    const moved = move(S.boardCursor, e.key);
    if (moved != null) { S.boardCursor = moved; redrawBoard(); e.preventDefault(); return; }
    if (e.key === 'Enter' || e.key === ' ') { pin('a', S.boardCursor); e.preventDefault(); }
    if (e.key === 'p' || e.key === 'P') { pin('b', S.boardCursor); e.preventDefault(); }
  });
  for (const which of ['a', 'b']) $(`dr-pin-${which}`).addEventListener('click', () => { S.pinTarget = which; syncPinTarget(); });
}

function syncPinTarget() {
  $('dr-pin-a').setAttribute('aria-pressed', String(S.pinTarget === 'a'));
  $('dr-pin-b').setAttribute('aria-pressed', String(S.pinTarget === 'b'));
}

function pin(which, i) {
  const other = which === 'a' ? 'b' : 'a';
  if (i === S.pins[which]) return;
  // Moving a light onto the other one swaps them, so the two lights stay different.
  if (i === S.pins[other]) S.pins[other] = S.pins[which];
  S.pins[which] = i;
  paintDraft();
  loadFollow(false);
  // Everything that names the two lights reads the new pair. The comparison is re-read from its recording: no new events.
  syncInsideButtons();
  renderInside();
  renderComparison();
}

// ── The lesson ───────────────────────────────────────────────────────────────────────────────────────────

function latestRound() { return S.view?.rounds.at(-1)?.number ?? 0; }
function viewedRound() { return S.round || latestRound(); }

function loadFollow(play) {
  stopTimer();
  const n = viewedRound();
  if (!n) { S.follow = null; S.stages = []; renderFollow(); redrawBoard(); renderControls(); return; }
  const res = check(S.api.follow('live', n, S.pins.a, S.pins.b));
  if (!res) return;
  S.follow = res.follow;
  S.stages = stagesFor(S.follow.a.round);
  S.stage = play && animate() ? 0 : S.stages.length - 1;
  S.paused = false;
  renderFollow();
  redrawBoard();
  renderControls();
  if (play && animate()) tick();
}

function stagesFor(kind) {
  if (kind === 'show') return ['ticket', 'target', 'button', 'light', 'seen', 'done'];
  if (kind === 'wrong') return ['ticket', 'heard', 'compare', 'decide', 'button', 'light', 'seen', 'done'];
  return ['ticket', 'heard', 'quiet', 'done'];
}

function tick() {
  stopTimer();
  if (S.paused || S.stage >= S.stages.length - 1) { renderControls(); return; }
  S.timer = setTimeout(() => { S.stage++; renderFollow(); redrawBoard(); renderControls(); tick(); }, 950);
}
function stopTimer() { if (S.timer) { clearTimeout(S.timer); S.timer = null; } }
const playing = () => S.follow && S.stage < S.stages.length - 1;   // also true while paused mid-round
// One guard for every way to start a lesson: the Show button and the shortcuts below the studio.
const lessonBlocked = () => !S.api || S.busy || playing();
const stageName = () => S.stages[S.stage] ?? 'done';
const reached = name => { const at = S.stages.indexOf(name); return at < 0 || S.stage >= at; };

function redrawBoard() {
  const n = viewedRound();
  const showNew = !S.follow || reached('light');
  const board = n ? boardAtRound(showNew ? n : n - 1) : '-'.repeat(P());
  paintBoard(board, n ? referenceAtRound(n) : null);
}

function renderFollow() {
  const f = S.follow;
  const label = $('dr-follow-round');
  if (!f) {
    $('dr-ticket').innerHTML = '';
    $('dr-lights').innerHTML = placeholderLights();
    $('dr-moral').textContent = '';
    label.textContent = '';
    $('dr-round-label').textContent = 'Nothing recorded yet';
    return;
  }
  const kind = f.a.round, st = stageName();
  label.textContent = `Round ${f.round}` + (S.round ? ' · a recording' : '');
  $('dr-round-label').textContent = `Round ${f.round} of ${latestRound()}`;
  const ticket = kind === 'show'
    ? `<span class="ticket show">Picture shown once <span class="split">→ ${P()} eyes</span></span>`
    : `<span class="ticket ${kind}">${kind === 'wrong' ? 'Wrong' : 'Right'}` +
      (reached('heard') ? ` <span class="split">one signal → ${f.verdictRecipients} controllers</span>` : '') + '</span>';
  $('dr-ticket').innerHTML = ticket;
  $('dr-lights').innerHTML = lightCard(f.a, 'a', st, kind) + lightCard(f.b, 'b', st, kind);
  $('dr-moral').textContent = st === 'done' ? moral(f) : '';
}

function placeholderLights() {
  return ['a', 'b'].map(w => `<article class="light ${w}"><h4><span class="tag">${w === 'a' ? '1' : '2'}</span>${cellName(S.pins[w])}</h4>
    <p class="small muted">Waiting for a picture.</p></article>`).join('');
}

function buttons(pressed, tried, target) {
  const seen = new Map(tried.filter(t => t.target === target).map(t => [t.button, t.color]));
  return `<span class="buttons4" aria-hidden="true">${[1, 2, 3, 4].map(b =>
    `<span class="${b === pressed ? 'pressed' : ''} ${seen.has(b) ? 'seen-c' + seen.get(b) : ''}"></span>`).join('')}</span>`;
}

function lightCard(s, which, st, kind) {
  const facts = [];
  const order = { ticket: 0, target: 1, heard: 1, compare: 2, quiet: 2, decide: 3, button: 4, light: 5, seen: 6, done: 9 };
  const at = order[st] ?? 9;
  const fact = (k, v, visibleFrom, now, extra = '') =>
    facts.push(`<li class="fact${at < visibleFrom ? ' dim' : ''}${now ? ' now' : ''}${extra}"><span class="k">${k}</span><span class="v">${v}</span></li>`);
  // Pressed buttons only show their color once that color has been seen on the board.
  const tried = s.tried.filter(t => t.round < s.roundNumber || reached('light'));
  if (kind === 'show') {
    fact('Target remembered', `${dot(s.target)} I want ${named(s.target)}`, 1, st === 'target');
    fact('Button pressed', `${buttons(s.button, tried, s.target)} button ${s.button ?? '—'}` + (s.decision === 'remembered' ? ' <span class="small muted">(learned before)</span>' : ''), 2, st === 'button');
    fact('Color seen', s.returnWire ? `${dot(s.seenAfter)} I saw ${named(s.seenAfter)}` : `${dot(null)} I can't see it`, 4, st === 'seen');
    fact('Your verdict', 'not given yet', 9, false);
    fact('Next choice', 'waits for your verdict', 9, false);
  } else if (kind === 'wrong') {
    const before = s.entryBefore != null ? s.entryBefore + 1 : null;
    fact('Target remembered', `${dot(s.target)} I want ${named(s.target)}`, 2, st === 'compare');
    fact('Button pressed', `${buttons(before, tried, s.target)} button ${before ?? '—'}`, 2, st === 'compare');
    fact('Color seen', s.returnWire ? `${dot(s.seenBefore)} I saw ${named(s.seenBefore)}` : `${dot(null)} I can't see it`, 2, st === 'compare');
    fact('Your verdict', `<span class="decision try">Wrong</span> <span class="small muted">same as every light</span>`, 1, st === 'heard');
    const keep = s.decision === 'keep';
    const choice = `<span class="decision ${s.decision}">${keep ? `Keep button ${before}` : `Try button ${s.button}`}</span>`;
    const result = at >= 5 ? ` → ${dot(s.lightAfter)} ${named(s.lightAfter)}` : '';
    const seenNow = at >= 6 ? (s.returnWire ? `, I see ${named(s.seenAfter)}` : ", I can't see it") : '';
    fact('Next choice', `${choice} ${at >= 4 ? buttons(s.button, tried, s.target) : ''}${result}${seenNow}`, 3, st === 'decide' || st === 'button' || st === 'light' || st === 'seen', keep && at >= 3 ? ' kept' : '');
  } else {
    fact('Target remembered', `${dot(s.target)} I want ${named(s.target)}`, 2, false);
    fact('Button pressed', `${buttons(s.entryBefore != null ? s.entryBefore + 1 : null, tried, s.target)}`, 2, false);
    fact('Color seen', s.returnWire ? `${dot(s.seenBefore)} I saw ${named(s.seenBefore)}` : `${dot(null)} I can't see it`, 2, false);
    fact('Your verdict', `<span class="decision keep">Right</span>`, 1, st === 'heard');
    fact('Next choice', 'Change nothing, press nothing', 2, st === 'quiet', ' kept');
  }
  const gap = s.verified ? '' : `<p class="small"><span class="dr-badge gap">Not verified</span> ${esc(s.gap ?? '')}</p>`;
  return `<article class="light ${which}" aria-label="Light ${which === 'a' ? 1 : 2}, ${s.cell}">
    <h4><span class="tag">${which === 'a' ? '1' : '2'}</span>${s.cell}</h4>
    <ol class="facts">${facts.join('')}</ol>${gap}</article>`;
}

function moral(f) {
  const { a, b } = f;
  const kind = a.round;
  if (kind === 'show') {
    const say = s => `${s.cell} wants ${named(s.target)} and shows ${named(s.lightAfter)}.`;
    return `${say(a)} ${say(b)} Now judge the whole picture.`;
  }
  if (kind === 'right') return 'Right ends the lesson. No light pressed a button and no memory changed.';
  const tries = [a, b].filter(s => s.decision === 'try'), keeps = [a, b].filter(s => s.decision === 'keep');
  let text;
  if (!a.returnWire) text = `Both heard “wrong.” Neither can see its own light, so both moved on to another button.`;
  else if (tries.length === 1) text = `Both heard “wrong.” Only ${tries[0].cell} saw the wrong color, so only ${tries[0].cell} tried another button. ${keeps[0].cell} kept its own.`;
  else if (tries.length === 2) text = `Both heard “wrong,” and neither saw its target, so both tried another button.`;
  else {
    // Two kept buttons say nothing about the rest of the board; the machine's own count before this verdict does.
    text = `Both heard “wrong,” but both already showed their target, so both kept their buttons.`;
    const missed = f.pixels - f.matchedBefore;
    text += missed === 0 ? ` Every light already matched your picture, so no light changed.`
      : ` ${missed} of ${f.pixels} lights did not match before this verdict; those are the ones that try another button.`;
  }
  if (tries.length) text += ' The new attempt can still be wrong.';
  if (S.prediction && S.predictRound === f.round) {
    const changed = tries.map(s => s.cell);
    const guess = S.prediction === 'both' ? [a.cell, b.cell] : S.prediction === 'neither' ? [] : [S.prediction];
    const same = guess.length === changed.length && guess.every(g => changed.includes(g));
    text += ` You guessed ${S.prediction === 'both' ? 'both' : S.prediction === 'neither' ? 'neither' : S.prediction}: ${same ? 'right' : 'not quite'}.`;
  }
  return text;
}

function renderControls() {
  const v = S.view;
  const lesson = v?.lesson;
  const latest = !S.round;
  const busy = S.busy || playing();
  $('dr-show').disabled = lessonBlocked();
  $('dr-again').disabled = lessonBlocked() || !v?.lessons.length;
  $('dr-teach-smile').disabled = $('dr-teach-heart').disabled = lessonBlocked();
  const awaiting = v?.awaitingVerdict;
  $('dr-verdict').hidden = !awaiting;
  $('dr-right').disabled = $('dr-wrong').disabled = busy || !latest;
  $('dr-verdict-q').textContent = !latest ? 'You are looking at a recording. Go back to the latest round to answer.'
    : `Attempt ${awaiting}: is the whole picture right?`;
  const showPredict = awaiting === 1 && latest && !busy && S.predictRound !== -1;
  $('dr-predict').hidden = !showPredict;
  if (showPredict) {
    const a = cellName(S.pins.a), b = cellName(S.pins.b);
    $('dr-predict-q').textContent = `If you say Wrong, which one should change: ${a} or ${b}?`;
    $('dr-predict-choices').innerHTML = [a, b, 'both', 'neither'].map(c =>
      `<button class="chip" type="button" data-guess="${c}" aria-pressed="${S.prediction === c}">${c === 'both' ? 'Both' : c === 'neither' ? 'Neither' : c}</button>`).join('') +
      '<button class="text-btn" type="button" data-guess="">Skip</button>';
    for (const btn of $('dr-predict-choices').children) btn.addEventListener('click', () => {
      S.prediction = btn.dataset.guess || null;
      if (!S.prediction) S.predictRound = -1;
      renderControls();
    });
  }
  $('dr-next').hidden = !(lesson?.approved) || !latest;
  if (lesson?.approved) {
    const last = lesson.attempts.at(-1);
    $('dr-next-text').textContent = `Lesson ${lesson.number} ended at ${last.matches} of ${P()} on attempt ${last.n}. The buttons it learned stay learned.`;
  }
  $('dr-say').textContent = !v || !lesson ? 'Show me your picture. Then just tell me if I got it right.'
    : lesson.approved ? 'Draw or pick another picture and show it, or take away its sight below.'
    : 'Judge the whole picture with one answer.';
  $('dr-show-note').textContent = lesson && !lesson.approved ? 'Showing a picture now starts a new lesson on the same machine.' : '';
  $('dr-pause').textContent = S.paused ? 'Play' : 'Pause';
  $('dr-pause').disabled = !playing() && !S.paused;
  $('dr-step-back').disabled = !S.follow || S.stage === 0;
  $('dr-step-next').disabled = !S.follow || S.stage >= S.stages.length - 1;
  $('dr-jump').disabled = !S.follow || S.stage >= S.stages.length - 1;
  $('dr-round-prev').disabled = viewedRound() <= 1 || busy;
  $('dr-round-next').disabled = !S.round || busy;
  $('dr-round-latest').hidden = !S.round;
}

async function guarded(fn) {
  if (S.busy) return;
  S.busy = true; renderControls();
  try { await fn(); } finally { S.busy = false; renderControls(); }
}

function applyView(view) {
  if (view.generation !== S.generation) { S.generation = view.generation; S.round = 0; S.comparison = null; }
  S.view = view;
}

function show() {
  if (lessonBlocked()) return;
  guarded(async () => {
    stopTimer();
    const name = $('dr-gallery').selectedOptions[0]?.dataset.name ?? '';
    const res = check(S.api.show(S.draft.join(''), name));
    if (!res) return;
    applyView(res.view);
    S.round = 0;
    S.prediction = null; S.predictRound = 0;
    paintDraft();
    renderAll(true);
  });
}

function verdict(right) {
  const attempt = S.view?.awaitingVerdict;
  if (!attempt || playing() || S.round) return;
  guarded(async () => {
    const res = check(S.api.verdict(attempt, right));
    if (!res) return;
    if (S.prediction && attempt === 1) S.predictRound = res.view.rounds.at(-1).number;
    applyView(res.view);
    renderAll(true);
  });
}

function renderAll(play) {
  loadFollow(play);
  renderInside();
  renderLessons();
  renderRounds();
  $('dr-status').textContent = `Anam is live · ${S.view.neurons} neurons, ${S.view.wires} wires · the Anam VM in your browser`;
}

// ── Inside this light ────────────────────────────────────────────────────────────────────────────────────

function renderInside() {
  const body = $('dr-inside-body');
  const run = S.insideRun;
  const round = run === 'live' ? viewedRound() : 0;
  if (run === 'live' && !round) { body.innerHTML = '<p class="muted">Show a picture to see inside a light.</p>'; return; }
  const cell = S.pins[S.insideWhich];
  const res = S.api.inspect(run, round, cell);
  if (!res.ok) { body.innerHTML = `<p class="muted">${esc(res.message)}</p>`; return; }
  const v = res.inspect;
  const ramNames = ['target', 'for off', 'for red', 'for yellow', 'for green', 'seen'];
  const before = v.ramBefore.match(/../g).map(h => parseInt(h, 16)), after = v.ramAfter.match(/../g).map(h => parseInt(h, 16));
  const ram = after.map((x, k) => `<div class="${x !== before[k] ? 'changed' : ''}"><span>RAM[${k}] ${ramNames[k]}</span><b>${before[k]}→${x}</b></div>`).join('');
  const events = v.events.map(e => `<tr><td class="num">${e.tick}</td><td>${e.role} <code>#${e.neuron}</code></td><td class="num"><code>${e.input}</code></td><td>${esc(e.meaning)}</td><td class="num">${e.instructions}</td><td>${e.sent.length ? e.sent.map(x => `<code>${x}</code>`).join(' ') : '—'}</td></tr>`).join('');
  const traces = v.events.filter(e => e.role === 'controller').map(e => {
    if (!e.steps.length) return `<p class="small"><span class="dr-badge gap">Not verified</span> No reconstructed path for tick ${e.tick}.</p>`;
    const key = [55, 58, 85, 97];
    const rows = e.steps.map(s => `<li class="${key.includes(s.pc) ? 'key' : ''}"><span class="pc">${s.pc}</span><span class="ins">${s.label ? `<span class="lbl">${esc(s.label)}:</span> ` : ''}${esc(s.text)}</span><span class="plain">${esc(s.plain)}</span><span class="did dr-mono">${esc(s.did)}</span></li>`).join('');
    return `<details class="dr-trace"${e.input === 9 ? ' open' : ''}><summary>See the instruction · tick ${e.tick}, ${esc(e.meaning)} · ${e.instructions} instructions</summary><ol>${rows}</ol></details>`;
  }).join('');
  const listing = v.controllerListing.map(l => `<li><span class="pc">${l.pc}</span><span class="hex">${l.bytes}</span><span>${l.label ? `<span class="lbl">${esc(l.label)}:</span> ` : ''}${esc(l.text)}</span><span class="plain">${esc(l.plain)}</span></li>`).join('');
  const motor = v.motorListing.map(l => `<li><span class="pc">${l.pc}</span><span class="hex">${l.bytes}</span><span>${esc(l.text)}</span><span></span></li>`).join('');
  const runName = run === 'live' ? 'your lesson' : run === 'blind' ? 'the machine without sight' : 'the machine with sight';
  body.innerHTML = `
    <p class="small">${esc(v.cell)} in round ${v.round} (${v.kind}) of ${runName}. ${v.verified ? '<span class="dr-badge ok">Verified against the recording</span>' : `<span class="dr-badge gap">Not verified</span> ${esc(v.gap ?? '')}`}
      ${run !== 'live' ? '<button class="text-btn" type="button" id="dr-inside-live">Back to your lesson</button>' : ''}</p>
    <div class="dr-ids">
      <div class="dr-id">Eye<b>#${v.eye}</b><span class="small muted">passes the picture's pixel on</span></div>
      <div class="dr-id">Controller<b>#${v.controller}</b><span class="small muted">remembers and decides</span></div>
      <div class="dr-id">Motor<b>#${v.motor}</b><span class="small muted">turns a button into a color</span></div>
      <div class="dr-id">Verdict relay<b>#${v.relay}</b><span class="small muted">shared by every light</span></div>
    </div>
    <p class="small"><b>Wires:</b> ${v.wires.map(w => `<code>#${w.from}→#${w.to}</code> ${esc(w.kind)}`).join(' · ')}${v.wires.length === 3 ? ' · <b>no return wire</b>: this controller cannot see its light' : ''}</p>
    <h3 class="small-heading">What the machine delivered in this round</h3>
    <div class="dr-table-wrap"><table class="dr-table"><thead><tr><th class="num">Tick</th><th>Neuron</th><th class="num">Payload</th><th>Meaning</th><th class="num">Instructions</th><th>Sent</th></tr></thead><tbody>${events}</tbody></table></div>
    <h3 class="small-heading">Controller memory, before → after</h3>
    <div class="dr-ram">${ram}</div>
    <p class="small muted">RAM[1] to RAM[4] hold the zero-based button this light uses for each target color. Motor memory: RAM[0] ${v.lightBefore} → ${v.lightAfter} (5 to 8 mean off, red, yellow, green; 0 means it never ran). Programs unchanged: ${v.programsUnchanged ? 'yes' : 'no'}.</p>
    <h3 class="small-heading">${esc(v.label)}</h3>
    <p class="small muted">The machine records each activation, not each instruction. These paths re-run the fixed controller program on the recorded input and memory. Register values are reconstructed, not observed.</p>
    ${traces || '<p class="small muted">This controller did not run in this round.</p>'}
    <details class="dr-trace"><summary>The controller program (100 bytes, the same in every light)</summary><ol class="dr-listing">${listing}</ol></details>
    <details class="dr-trace"><summary>This light's motor program (its own button wiring)</summary><ol class="dr-listing">${motor}</ol></details>`;
  $('dr-inside-live')?.addEventListener('click', () => { S.insideRun = 'live'; renderInside(); });
}

// ── Lessons, rounds, comparison ──────────────────────────────────────────────────────────────────────────

function mini(board) {
  return `<span class="mini" style="grid-template-columns:repeat(${S.side},1fr)" aria-hidden="true">${[...board].map(ch => `<i class="${ch === '-' ? 'u' : 'c' + ch}"></i>`).join('')}</span>`;
}

function renderLessons() {
  const lessons = S.view?.lessons ?? [];
  $('dr-lessons').innerHTML = lessons.slice().reverse().map(l => {
    const known = l.number > 1 ? `<p class="small">${l.knownCells} of ${P()} lights had met this same color in an earlier lesson; ${l.knownMatched} of them were right on the first attempt.</p>` : '';
    const attempts = l.attempts.map(a => `<div class="dr-attempt">${mini(a.board)}<div>Attempt ${a.n}: <b>${a.matches}/${P()}</b></div><div class="muted">${a.verdict ?? 'waiting'}</div></div>`).join('');
    return `<article class="dr-lesson"><h3>Lesson ${l.number} · ${esc(l.name)} ${l.approved ? '<span class="dr-badge ok">ended with Right</span>' : ''}</h3>
      ${known}<div class="dr-attempts"><div class="dr-attempt">${mini(l.reference)}<div>Shown once</div><div class="muted">reference</div></div>${attempts}</div></article>`;
  }).join('') || '<p class="muted">No lessons yet.</p>';
}

function renderRounds() {
  const rounds = S.view?.rounds ?? [];
  $('dr-rounds').innerHTML = rounds.length ? `<thead><tr><th>Round</th><th>Kind</th><th class="num">Ticks</th><th class="num">Events</th><th class="num">Sent</th><th class="num">Instructions</th><th class="num">Compute ms</th><th class="num">Recording ms</th></tr></thead><tbody>` +
    rounds.slice().reverse().map(r => `<tr><td>${r.number}</td><td>${r.kind}</td><td class="num">${r.ticks}</td><td class="num">${r.delivered}</td><td class="num">${r.transmitted}</td><td class="num">${r.instructions}</td><td class="num">${r.computeMs.toFixed(2)}</td><td class="num">${r.captureMs.toFixed(2)}</td></tr>`).join('') + '</tbody>' : '';
  const v = S.view;
  $('dr-rounds-note').textContent = v ? `.NET WebAssembly in this tab · ${v.side} × ${v.side} · ${v.neurons} neurons, ${v.wires} wires · seed ${v.seed} · tracing on (each activation is recorded for the evidence) · compute is injection and delivery; recording is reading the evidence back. Room for about ${v.roundsLeft} more rounds before the record book is full.` : '';
}

function compare(mode) {
  guarded(async () => {
    const res = S.api.compare(mode);
    if (!res.ok) { $('dr-cmp-note').textContent = res.message; return; }
    $('dr-cmp-note').textContent = '';
    S.comparison = res.comparison;
    renderComparison();
  });
}

function renderComparison() {
  const c = S.comparison;
  if (!c) { $('dr-cmp-body').innerHTML = ''; return; }
  const rows = c.attempts.map(a => `<div class="dr-cmp-row"><div><b>Attempt ${a.n}</b><div class="small muted">${a.verdict}</div></div>
    <div class="side">${mini(a.sightedBoard)}<div><b>${a.sightedMatches}/${P()}</b><div class="small muted">with sight</div></div></div>
    <div class="side">${mini(a.blindBoard)}<div><b>${a.blindMatches}/${P()}</b><div class="small muted">without sight</div></div></div></div>`).join('');
  const checks = c.checks.map(k => `<li class="${k.passed ? '' : 'fail'}">${esc(k.label)}</li>`).join('');
  const f = check(S.api.follow('blind', 0, S.pins.a, S.pins.b))?.follow;
  const blindStory = f ? `<h3 class="small-heading">The same two lights, without sight, in the last round</h3>
    <div class="dr-lights">${lightCard(f.a, 'a', 'done', f.a.round)}${lightCard(f.b, 'b', 'done', f.b.round)}</div><p class="dr-moral">${esc(moral(f))}</p>` : '';
  $('dr-cmp-body').innerHTML = `<p><b>${esc(c.label)}.</b> Verdicts: ${c.verdicts.join(', ')}. ${c.sightedWires} wires with sight, ${c.blindWires} without. Return signals delivered without sight: ${c.blindReturnEvents}.</p>
    <div class="dr-cmp">${rows}</div>
    <ul class="dr-checks">${checks}</ul>
    ${c.verified ? '' : '<p class="notice">A check failed, so this comparison is not a fair test.</p>'}
    ${blindStory}
    <div class="row"><button type="button" id="dr-cmp-inside">Look inside ${cellName(S.pins.a)} without sight</button></div>`;
  $('dr-cmp-inside').addEventListener('click', () => {
    S.insideRun = 'blind'; S.insideWhich = 'a'; syncInsideButtons(); renderInside();
    $('inside').scrollIntoView({ behavior: reduced.matches ? 'auto' : 'smooth' });
  });
}

function syncInsideButtons() {
  $('dr-inside-a').setAttribute('aria-pressed', String(S.insideWhich === 'a'));
  $('dr-inside-b').setAttribute('aria-pressed', String(S.insideWhich === 'b'));
  $('dr-inside-a').textContent = `Light 1 · ${cellName(S.pins.a)}`;
  $('dr-inside-b').textContent = `Light 2 · ${cellName(S.pins.b)}`;
}

// ── Benchmark ────────────────────────────────────────────────────────────────────────────────────────────

async function runBench() {
  if (S.bench) return;
  const side = Number($('dr-bench-side').value);
  const device = `browser, ${navigator.hardwareConcurrency || '?'} logical cores, ${matchMedia('(pointer: coarse)').matches ? 'touch' : 'mouse'} input`;
  const token = { cancelled: false };
  S.bench = token;
  $('dr-bench-run').disabled = true; $('dr-bench-cancel').disabled = false;
  const progress = t => { $('dr-bench-progress').textContent = t; };
  const pause = () => new Promise(r => setTimeout(r, 0));
  try {
    if (!check(S.api.benchStart(side, device))) return;
    const steps = [
      ...[0, 1, 2, 3].map(i => ['Warming up fresh lessons', () => S.api.benchEpisode(173 + i, true)]),
      ...Array.from({ length: 24 }, (_, i) => ['Timing fresh lessons', () => S.api.benchEpisode(173 + i, false)]),
      ...Array.from({ length: 5 }, () => ['Warming up redraws', () => S.api.benchRedraws(8, true)]),
      ...Array.from({ length: 32 }, () => ['Timing redraws', () => S.api.benchRedraws(8, false)]),
    ];
    for (let k = 0; k < steps.length; k++) {
      if (token.cancelled) { progress('Cancelled. Nothing was kept.'); S.api.benchCancel(); return; }
      progress(`${steps[k][0]} · ${Math.round(100 * k / steps.length)}%`);
      await pause();
      if (!check(steps[k][1]())) return;
    }
    const res = check(S.api.benchReport());
    if (!res) return;
    progress('Done.');
    renderBench(res.report);
  } finally {
    S.bench = null;
    $('dr-bench-run').disabled = false; $('dr-bench-cancel').disabled = true;
  }
}

function renderBench(r) {
  const m = r.metadata;
  const row = (name, s) => s ? `<tr><td>${name}</td><td class="num">${s.count}</td><td class="num">${s.p50Ms.toFixed(3)}</td><td class="num">${s.p95Ms.toFixed(3)}</td><td class="num">${s.perSecond.toFixed(1)}</td><td class="num">${Math.round(s.eventsPerRun)}</td><td class="num">${Math.round(s.instructionsPerRun)}</td><td class="num">${s.ticksPerRun.toFixed(1)}</td><td class="num">${s.attemptsPerRun.toFixed(2)}</td></tr>` : '';
  const json = JSON.stringify({ metadata: m, firstExposure: r.firstExposure, episodes: r.episodes, redraws: r.redraws }, null, 2);
  $('dr-bench-body').innerHTML = `<p class="small">${esc(m.runtime)} · ${esc(m.os)} · ${esc(m.architecture)} · ${esc(m.build)} build · ${esc(m.device)} · ${m.side} × ${m.side}, ${m.neurons} neurons, ${m.wires} wires · seed ${m.seed} · tracing ${m.tracing ? 'on' : 'off'}</p>
    <div class="dr-table-wrap"><table class="dr-table"><thead><tr><th>Run</th><th class="num">Count</th><th class="num">p50 ms</th><th class="num">p95 ms</th><th class="num">Per second</th><th class="num">Events</th><th class="num">Instructions</th><th class="num">Ticks</th><th class="num">Attempts</th></tr></thead>
    <tbody>${row('First exposure', r.firstExposure)}${row('Full correction episode', r.episodes)}${row('Redraw with learned buttons', r.redraws)}</tbody></table></div>
    <p class="small muted">${esc(m.note)} One repetition; the command-line benchmark runs five and reports medians.</p>
    <details><summary>Machine-readable result</summary><pre class="dr-bench-json">${esc(json)}</pre></details>`;
}

// ── Setup ────────────────────────────────────────────────────────────────────────────────────────────────

function setSize(side, picture) {
  S.side = side;
  buildGrid($('dr-draft'), 'draft');
  buildGrid($('dr-board'), 'board');
  const scale = v => Math.min(side * side - 1, Math.floor(v));
  const at = (x, y) => scale(Math.floor(y * side / 8) * side + Math.floor(x * side / 8));
  S.pins = { a: at(1, 1), b: at(2, 2) };
  S.cursor = S.pins.a; S.boardCursor = S.pins.a;
  S.draft = [...picture].map(Number);
  paintDraft();
  syncInsideButtons();
}

function galleryPicture(name) {
  const p = P();
  if (name === 'heart') return S.api.scale(S.heart, S.side).picture;
  if (name === 'smile') return S.api.scale(S.smile, S.side).picture;
  if (name === 'blank') return '0'.repeat(p);
  if (name === 'solid') return '1'.repeat(p);
  if (name === 'stripes') return Array.from({ length: p }, (_, i) => String(1 + Math.floor(i / S.side) % 3)).join('');
  return null;
}

function wire() {
  $('dr-show').addEventListener('click', show);
  $('dr-right').addEventListener('click', () => verdict(true));
  $('dr-wrong').addEventListener('click', () => verdict(false));
  $('dr-clear').addEventListener('click', () => { S.draft = Array(P()).fill(0); paintDraft(); });
  $('dr-back').addEventListener('click', () => { S.draft = [...S.view.lesson.reference].map(Number); paintDraft(); });
  $('dr-gallery').addEventListener('change', () => {
    const pic = galleryPicture($('dr-gallery').value);
    if (pic) { S.draft = [...pic].map(Number); paintDraft(); }
  });
  for (const o of $('dr-gallery').options) o.dataset.name = o.textContent.replace(/ \(.*\)/, '');
  $('dr-pause').addEventListener('click', () => { S.paused = !S.paused; renderControls(); if (!S.paused) tick(); });
  $('dr-step-back').addEventListener('click', () => { stopTimer(); S.paused = true; S.stage = Math.max(0, S.stage - 1); renderFollow(); redrawBoard(); renderControls(); });
  $('dr-step-next').addEventListener('click', () => { stopTimer(); S.paused = true; S.stage = Math.min(S.stages.length - 1, S.stage + 1); renderFollow(); redrawBoard(); renderControls(); });
  $('dr-jump').addEventListener('click', () => { stopTimer(); S.paused = false; S.stage = S.stages.length - 1; renderFollow(); redrawBoard(); renderControls(); });
  $('dr-round-prev').addEventListener('click', () => { S.round = viewedRound() - 1; loadFollow(false); renderInside(); });
  $('dr-round-next').addEventListener('click', () => { const n = viewedRound() + 1; S.round = n >= latestRound() ? 0 : n; loadFollow(false); renderInside(); });
  $('dr-round-latest').addEventListener('click', () => { S.round = 0; loadFollow(false); renderInside(); });
  $('dr-motion').addEventListener('change', () => { if (!animate()) $('dr-jump').click(); });
  $('dr-another').addEventListener('click', () => {
    const next = S.view.lesson.reference === galleryPicture('heart') ? 'smile' : 'heart';
    $('dr-gallery').value = next; S.draft = [...galleryPicture(next)].map(Number); paintDraft();
    $('dr-say').textContent = 'Draw or pick another picture, then show it once. Anam keeps the buttons it learned.';
    $('dr-draft').focus();
  });
  // Each shortcut checks the guard before it touches the gallery or the draft.
  $('dr-again').addEventListener('click', () => { if (lessonBlocked()) return; S.draft = [...S.view.lessons.at(-1).reference].map(Number); paintDraft(); show(); scrollToStudio(); });
  $('dr-teach-smile').addEventListener('click', () => { if (lessonBlocked()) return; $('dr-gallery').value = 'smile'; S.draft = [...galleryPicture('smile')].map(Number); paintDraft(); show(); scrollToStudio(); });
  $('dr-teach-heart').addEventListener('click', () => { if (lessonBlocked()) return; $('dr-gallery').value = 'heart'; S.draft = [...galleryPicture('heart')].map(Number); paintDraft(); show(); scrollToStudio(); });
  $('dr-inside-a').addEventListener('click', () => { S.insideWhich = 'a'; syncInsideButtons(); renderInside(); });
  $('dr-inside-b').addEventListener('click', () => { S.insideWhich = 'b'; syncInsideButtons(); renderInside(); });
  $('dr-cmp-yours').addEventListener('click', () => compare('yours'));
  $('dr-cmp-preset').addEventListener('click', () => compare('three-wrong'));
  $('dr-bench-run').addEventListener('click', runBench);
  $('dr-bench-cancel').addEventListener('click', () => { if (S.bench) S.bench.cancelled = true; });
  $('dr-size').addEventListener('change', () => {
    const side = Number($('dr-size').value);
    if (S.view?.rounds.length && !confirm(`Start a fresh ${side} × ${side} machine? This machine and everything it learned are set aside.`)) { $('dr-size').value = String(S.side); return; }
    guarded(async () => {
      stopTimer();
      const res = check(S.api.fresh(side, true));
      if (!res) { $('dr-size').value = String(S.side); return; }
      applyView(res.view);
      S.comparison = null; renderComparison();
      S.insideRun = 'live';
      setSize(side, S.api.scale(S.heart, side).picture);
      $('dr-gallery').value = 'heart';
      renderAll(false);
    });
  });
}

function scrollToStudio() { $('studio').scrollIntoView({ behavior: reduced.matches ? 'auto' : 'smooth' }); }

async function start() {
  buildPalette();
  $('dr-motion').checked = !reduced.matches;
  try {
    const api = await startDrawingEngine();
    S.api = api;
    S.heart = api.state.heart; S.smile = api.state.smile; S.listing = api.state.listing;
    applyView(api.state.view);
    setSize(api.state.view.side, S.heart);
    $('dr-gallery').value = 'heart';
    wireDraft(); wireBoard(); wire();
    renderAll(false);
  } catch (error) {
    $('dr-status').textContent = 'The machine could not start';
    fail(`Anam could not start in this browser (${error.message}). Nothing was sent anywhere. Reload the page to try again; if it keeps failing, the browser may not support WebAssembly.`);
    $('dr-show').disabled = true;
  }
}

start();
