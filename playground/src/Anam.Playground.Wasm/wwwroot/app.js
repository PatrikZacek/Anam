import { createAdam, cardSvg } from './adam.js?v=dev';
import { startLiveEngine } from './engine.js?v=dev';
import { createMachineView } from './machine.js?v=dev';

const CARDS = ['red circle', 'red square', 'blue circle', 'blue square'];
const ACTIONS = ['Stand', 'Sit'];
const VERB = ['stands', 'sits'];
const STAND = 0, SIT = 1;
const motion = !matchMedia('(prefers-reduced-motion: reduce)').matches;
const beat = () => new Promise(r => setTimeout(r, motion ? 420 : 0));

const $ = id => document.getElementById(id);
const el = {
  stage: $('stage'), controls: $('controls'), say: $('say'), shown: $('shown-card'),
  slotB: $('slot-b'), nameA: $('name-a'), byteA: $('byte-a'), byteB: $('byte-b'),
  verdictA: $('verdict-a'), verdictB: $('verdict-b'), badge: $('context-badge'),
  status: $('runtime-status'), inspector: $('inspector-body'), log: $('log'), logWrap: $('log-wrap'),
  dialog: $('confirm'),
};
const dogA = createAdam($('dog-a'), { title: 'Adam, a small robot dog' });
const dogB = createAdam($('dog-b'), { title: 'Copy B of Adam' });

// ---- State -----------------------------------------------------------------------------------

const S = {
  engine: null,
  mode: 'intro',          // intro | guided | free
  step: 0,                // index into GUIDED while mode === 'guided'
  split: false,
  phase: 'idle',          // idle | answer (waiting for the visitor's answer) | done (feedback shown)
  cue: null,
  decision: null, feedback: null,     // one Adam
  pair: null, pairFeedback: null,     // two copies
  guess: null,
  learner: { preference: 0 }, learnerA: null, learnerB: null,
  history: [],
  endings: {},
  busy: false,
  error: null,
  version: 0,             // bumps whenever the learner changes, so recordings are re-read
  latest: null,           // 'answer' or 'lesson': the activation that happened last
  machine: null,
};

// ---- Guided lesson ---------------------------------------------------------------------------
// An illustrative lesson driven by the real learner. Expected values are verified by the
// playground tests (tests/Anam.Playground.Tests), not hard-coded into what the page shows.

const SHAPE_RULE_1 = 'Stand for circles. Sit for squares.';
const SHAPE_RULE_2 = 'Sit for circles. Stand for squares.';
const COLOR_RULE = 'Sit for red. Stand for blue.';

const GUIDED = [
  { kind: 'trial', rule: SHAPE_RULE_1, cue: 0, expected: STAND,
    intro: 'Card 1 of 2. Show Adam the card. He has never seen one before.',
    after: () => 'Both color and shape could explain this answer: red goes with Stand, and so does circle.' },
  { kind: 'trial', rule: SHAPE_RULE_1, cue: 2, expected: STAND,
    intro: 'Card 2 of 2. Same shape, different color.',
    after: fb => fb.correct
      ? explainFeedback(fb)
      : `Adam got it wrong, and that is what taught him. The color changed, but the right action stayed the same. ${explainFeedback(fb, true)}` },
  { kind: 'split',
    intro: 'Now copy Adam twice. Both copies forget the answers to this rule. <b>A</b> keeps his learned byte. <b>B</b> has that one byte erased.' },
  { kind: 'duel', rule: SHAPE_RULE_2, cue: 0, expected: SIT, ending: null,
    intro: 'A new rule that only you know. Show both copies the same card.',
    after: () => 'Neither copy knew the new rule, so both stood. Both received the same correction.' },
  { kind: 'duel', rule: SHAPE_RULE_2, cue: 1, expected: STAND, ending: 'shape', guess: true,
    intro: 'One more card. Watch closely.',
    after: () => `Same cards, same correction, different answers. Only one byte differs. ${byteMoves()}` },
  { kind: 'rewind',
    intro: 'Was A just smarter? Go back to the moment of the copy and try a rule about <b>color</b> instead. Same cards, and the first correction is identical.' },
  { kind: 'duel', rule: COLOR_RULE, cue: 0, expected: SIT, ending: null,
    intro: 'Same first card as before.',
    after: () => 'Exactly as before: both stood, both were corrected to Sit.' },
  { kind: 'duel', rule: COLOR_RULE, cue: 1, expected: SIT, ending: 'color', guess: true,
    intro: 'The same red square as last time.',
    after: () => `The copies gave the very same answers as last time. Under this rule, B is the one who is right. ${byteMoves()}` },
  { kind: 'finale' },
];

// ---- Engine calls ----------------------------------------------------------------------------

function call(name, ...args) {
  const result = S.engine[name](...args);
  if (!result.ok) {
    S.error = result.message;
    if (result.code === 'runtime') el.status.textContent = 'The learner reported an error. Start over to recover.';
    render();
    return null;
  }
  S.error = null;
  S.version++;
  S.latest = /^predict/i.test(name) ? 'answer' : /^observe/i.test(name) ? 'lesson' : null;
  return result;
}

async function act(fn) {
  if (S.busy || !S.engine) return;
  S.busy = true; render();
  try { await fn(); } finally { S.busy = false; render(); }
}

function showCard(cue) {
  el.shown.innerHTML = cue == null ? '' : `${cardSvg(cue, 88)}<span class="card-name">${cap(CARDS[cue])}</span>`;
  el.shown.classList.toggle('visible', cue != null);
}

async function predictSingle(cue) {
  showCard(cue);
  S.cue = cue; S.feedback = null;
  await beat();
  const r = call('predict', cue);
  if (!r) return;
  S.decision = r.decision; S.learner = r.learner;
  const held = S.prev === r.decision.action;
  S.prev = r.decision.action;
  dogA.setPose(r.decision.action);
  say(`${cap(CARDS[cue])}: Adam ${VERB[r.decision.action]}${held ? ' again' : ''}.`);
  S.phase = 'answer';
}

function observeSingle(action) {
  const r = call('observe', action);
  if (!r) return;
  S.feedback = r.feedback; S.learner = r.learner;
  dogA.setMood(r.feedback.correct ? 'right' : 'wrong');
  record({ who: 'Adam', cue: S.cue, predicted: [r.feedback.predicted], desired: action });
  S.phase = 'done';
}

async function predictPair(cue) {
  showCard(cue);
  S.cue = cue; S.pairFeedback = null; S.guess = null;
  clearVerdicts();
  await beat();
  const r = call('predictBoth', cue);
  if (!r) return;
  S.pair = r;
  dogA.setPose(r.a.action); dogB.setPose(r.b.action);
  say(`${cap(CARDS[cue])}: ` + (r.a.action === r.b.action
    ? `both copies ${ACTIONS[r.a.action].toLowerCase()}.`
    : `A ${VERB[r.a.action]}, B ${VERB[r.b.action]}.`));
  S.phase = 'answer';
}

function observePair(action) {
  const r = call('observeBoth', action);
  if (!r) return;
  S.pairFeedback = r; S.learnerA = r.learnerA; S.learnerB = r.learnerB;
  setVerdict(el.verdictA, dogA, r.a.correct);
  setVerdict(el.verdictB, dogB, r.b.correct);
  record({ who: 'A · B', cue: S.cue, predicted: [r.a.predicted, r.b.predicted], desired: action, guess: S.guess });
  S.phase = 'done';
}

function doSplit() {
  const r = call('split');
  if (!r) return;
  S.split = true; S.learnerA = r.a; S.learnerB = r.b;
  S.pair = null; S.pairFeedback = null; S.decision = null; S.feedback = null;
  enterSplitView();
  say(`A keeps RAM[0] = ${fmt(r.a.preference)}. B starts at ${fmt(r.b.preference)}.`);
}

function doRewind() {
  const r = call('rewind');
  if (!r) return;
  S.learnerA = r.a; S.learnerB = r.b; S.pair = null; S.pairFeedback = null;
  dogA.reset(); dogB.reset(); clearVerdicts(); showCard(null);
  say(`Back at the copy: A has RAM[0] = ${fmt(r.a.preference)}, B has ${fmt(r.b.preference)}.`);
}

function enterSplitView() {
  el.stage.dataset.split = 'true';
  el.slotB.hidden = false;
  el.nameA.textContent = 'A · Experience kept';
  dogA.reset(); dogB.reset(); showCard(null); clearVerdicts();
  requestAnimationFrame(() => el.stage.classList.add('splitting'));
}

function leaveSplitView() {
  el.stage.dataset.split = 'false';
  el.stage.classList.remove('splitting');
  el.slotB.hidden = true;
  el.nameA.textContent = 'Adam';
  dogA.reset(); clearVerdicts(); showCard(null);
  S.prev = null;
}

function freshStart() {
  const r = call('startOver');
  if (!r) return;
  Object.assign(S, { split: false, phase: 'idle', cue: null, decision: null, feedback: null,
    pair: null, pairFeedback: null, guess: null, learner: r.learner, learnerA: null, learnerB: null,
    history: [], endings: {} });
  leaveSplitView(); say('');
}

// ---- Rendering -------------------------------------------------------------------------------

function render() {
  el.badge.textContent = S.mode === 'guided' ? 'Guided example' : 'Your session';
  el.badge.classList.toggle('guided', S.mode === 'guided');
  renderBytes();
  renderControls();
  renderInspector();
  renderLog();
  renderMachine();
}

function renderMachine() {
  const box = $('machine');
  if (!S.engine || !box.open) return;
  try {
    S.machine ??= createMachineView($('machine-body'), S.engine);
    S.machine.refresh(S.version, S.split, S.latest);
  } catch (error) {
    $('machine-body').innerHTML = `<p class="muted">The recording could not be shown: ${error.message}</p>`;
  }
}

function renderBytes() {
  const a = S.split ? S.learnerA : S.learner;
  setByte(el.byteA, a?.preference ?? 0, true);
  if (S.split) setByte(el.byteB, S.learnerB?.preference ?? 0, false);
}

function setByte(node, value, primary) {
  node.querySelector('b').textContent = fmt(value);
  node.classList.toggle('lit', value !== 0);
  node.classList.toggle('kept', primary && S.split);
  node.title = `RAM[0] = ${fmt(value)}: ${leanText(value)}`;
}

function renderControls() {
  const c = el.controls;
  const focusInside = c.contains(document.activeElement);
  if (!S.engine) {
    c.innerHTML = S.error
      ? `<p class="notice">${S.error}</p><p class="muted">Live learning is off. The published results below don't need the learner.</p>
         <div class="row"><button class="primary" data-act="retry">Try again</button><a class="link" href="#research">Explore the research</a></div>`
      : `<div class="row"><button class="primary" disabled>Teach Adam</button><a class="link" href="#research">Explore the research</a><a class="link designer-link" href="designer/">Build your own circuit →</a></div>
         <p class="muted">Loading the learner (about 2 MB, once).</p>`;
  } else if (S.mode === 'intro') {
    c.innerHTML = `<div class="row"><button class="primary big" data-act="start-guided">Teach Adam</button>
      <a class="link" href="#research">Explore the research</a>
      <a class="link designer-link" href="designer/">Build your own circuit →</a></div>`;
  } else if (S.mode === 'guided') {
    c.innerHTML = renderGuided();
  } else {
    c.innerHTML = S.split ? renderFreeDuel() : renderFreeSingle();
  }
  if (S.error && S.engine) c.insertAdjacentHTML('afterbegin', `<p class="notice" role="alert">${S.error}</p>`);
  c.querySelectorAll('button').forEach(b => { if (S.busy && !b.dataset.always) b.disabled = true; });
  if (focusInside) (c.querySelector('button.primary:not([disabled])') ?? c.querySelector('button:not([disabled])'))?.focus({ preventScroll: true });
}

function ruleBanner(rule) {
  return rule ? `<p class="rule"><span>Secret rule</span>${rule}</p>` : '';
}

function answerButtons(expected, prompt = 'What should Adam have done?') {
  return `<p class="prompt">${prompt}</p><div class="row answers">
    ${ACTIONS.map((name, i) => `<button class="answer ${expected === i ? 'expected' : ''}" data-act="answer" data-value="${i}">
      ${name}${expected === i ? '<small>rule says</small>' : ''}</button>`).join('')}</div>`;
}

function renderGuided() {
  const step = GUIDED[S.step];
  const progress = `<p class="progress">Step ${Math.min(S.step + 1, GUIDED.length)} of ${GUIDED.length}
    <button class="text-btn" data-act="to-free" data-always="1">Skip to free play</button></p>`;
  let body = '';
  if (step.kind === 'trial') {
    body = ruleBanner(step.rule) + `<p>${step.intro}</p>`;
    if (S.phase === 'idle') body += `<div class="row"><button class="primary" data-act="g-show">Show the ${CARDS[step.cue]}</button></div>`;
    else if (S.phase === 'answer') body += answerButtons(step.expected);
    else body += `<p class="explain">${step.after(S.feedback)}</p><div class="row"><button class="primary" data-act="g-next">Next</button></div>`;
  } else if (step.kind === 'split') {
    body = `<p>${step.intro}</p>`;
    body += S.split
      ? `<p class="explain">${zeroByteNote()}</p><div class="row"><button class="primary" data-act="g-next">Next</button></div>`
      : `<div class="row"><button class="primary" data-act="g-split">Make two copies</button></div>`;
  } else if (step.kind === 'duel') {
    body = ruleBanner(step.rule) + `<p>${step.intro}</p>`;
    if (S.phase === 'idle') body += `<div class="row"><button class="primary" data-act="g-show-both">Show both the ${CARDS[step.cue]}</button></div>`;
    else if (S.phase === 'answer') body += (step.guess ? guessBlock() : '') + answerButtons(step.expected, 'What should they have done?');
    else body += `<p class="explain">${step.after()}</p>${step.guess ? guessResult() : ''}
      ${step.ending ? whyBlock(true) : ''}
      <div class="row"><button class="primary" data-act="g-next">${step.ending === 'shape' ? 'Try a color rule' : 'Next'}</button></div>`;
  } else if (step.kind === 'rewind') {
    body = `<p>${step.intro}</p><div class="row"><button class="primary" data-act="g-rewind">Go back to the copy</button></div>`;
  } else if (step.kind === 'finale') {
    body = finale();
  }
  return progress + body;
}

function finale() {
  const e = S.endings;
  const cell = r => r ? `${r.a ? '✓' : '✗'} A ${VERB[r.aAction]} · ${r.b ? '✓' : '✗'} B ${VERB[r.bAction]}` : 'not played';
  return `<div class="endings">
      <div class="ending"><h3>Shape rule</h3><p>${cell(e.shape)}</p></div>
      <div class="ending"><h3>Color rule</h3><p>${cell(e.color)}</p></div>
    </div>
    <p>The two copies made the same predictions both times. The rule decided who was right.</p>
    <p class="question">What did that one byte remember?</p>
    <details class="reveal"><summary>Our answer</summary>
      <p>RAM[0] remembered that, on the earlier cards, <b>shape</b> had been the more reliable feature. On a new task it tilts Adam toward shape whenever the evidence is otherwise even. That helps when the next rule is about shape again, and it costs him when the rule turns out to be about color.</p>
      <p>The study measured the same trade-off on 96 fresh histories. Scroll down for the numbers.</p>
    </details>
    <div class="row"><button class="primary" data-act="to-free">Play freely</button><a class="link" href="#research">See the published results</a></div>`;
}

function renderFreeSingle() {
  let html = `<p class="mode-title">Free play <span class="muted">· one Adam</span></p>`;
  if (S.phase === 'answer') {
    html += `<p>Adam ${VERB[S.decision.action]} for the ${CARDS[S.cue]}.</p>` + answerButtons(null);
  } else {
    if (S.feedback) html += `<p class="explain">${explainFeedback(S.feedback)}</p>`;
    html += `<p class="prompt">Pick a rule in your head, then show Adam a card.</p>${cardPicker()}`;
  }
  html += `<div class="row tools">
      <button data-act="new-rule" ${S.phase === 'answer' ? 'disabled title="Answer the current card first"' : ''}>New rule</button>
      <button data-act="start-over">Start over</button>
      <button data-act="free-split" ${S.phase === 'answer' ? 'disabled title="Answer the current card first"' : ''}>Make two copies</button>
      <button class="text-btn" data-act="start-guided" data-always="1">Replay the guided lesson</button></div>`;
  return html;
}

function renderFreeDuel() {
  let html = `<p class="mode-title">Free play <span class="muted">· two copies</span></p>`;
  if (S.phase === 'answer') {
    html += guessBlock() + answerButtons(null, 'What should they have done?');
  } else {
    if (S.pairFeedback) html += guessResult() + whyBlock(false);
    else html += `<p class="explain">${zeroByteNote()}</p>`;
    html += `<p class="prompt">Show both copies a card.</p>${cardPicker()}`;
  }
  html += `<div class="row tools">
      <button data-act="rewind">Back to the copy</button>
      <button data-act="rejoin">Back to one Adam</button>
      <button data-act="start-over">Start over</button></div>`;
  return html;
}

function cardPicker() {
  return `<div class="cards" role="group" aria-label="Cards">${CARDS.map((name, cue) =>
    `<button class="card-btn" data-act="card" data-value="${cue}" aria-label="Show the ${name}">${cardSvg(cue, 54)}<span>${cap(name)}</span></button>`).join('')}</div>`;
}

function guessBlock() {
  const options = [['a', 'A'], ['b', 'B'], ['both', 'Both'], ['neither', 'Neither']];
  return `<p class="prompt">Before you answer: who will be right?</p>
    <div class="row guesses" role="group" aria-label="Your guess">${options.map(([v, label]) =>
      `<button class="chip ${S.guess === v ? 'on' : ''}" aria-pressed="${S.guess === v}" data-act="guess" data-value="${v}">${label}</button>`).join('')}</div>`;
}

function guessResult() {
  const f = S.pairFeedback;
  if (!f) return '';
  const actual = f.a.correct && f.b.correct ? 'both' : f.a.correct ? 'a' : f.b.correct ? 'b' : 'neither';
  const said = { a: 'A was right', b: 'B was right', both: 'Both were right', neither: 'Neither was right' }[actual];
  if (!S.guess) return `<p class="result">${said}.</p>`;
  return `<p class="result">${said}. ${S.guess === actual ? 'Your guess was correct.' : 'Not what you guessed.'}</p>`;
}

function whyBlock(open) {
  const p = S.pair;
  if (!p || p.a.action === p.b.action) return '';
  return `<details class="why" ${open ? 'open' : ''}><summary>Why did they disagree?</summary>${whyText(p.a, p.b)}</details>`;
}

function whyText(a, b) {
  const same = a.colorVotes === b.colorVotes && a.shapeVotes === b.shapeVotes &&
               a.colorForecast === b.colorForecast && a.shapeForecast === b.shapeForecast;
  const evidence = same
    ? `<p>Both copies saw the same cards and received the same corrections, so their evidence is identical. Color says <b>${ACTIONS[a.colorForecast]}</b> (${Math.abs(a.colorVotes)} vote${Math.abs(a.colorVotes) === 1 ? '' : 's'}). Shape says <b>${ACTIONS[a.shapeForecast]}</b> (${Math.abs(a.shapeVotes)} vote${Math.abs(a.shapeVotes) === 1 ? '' : 's'}).</p>`
    : `<p>Their evidence differs: they have seen different answers since the copy.</p>`;
  return evidence + `<p class="muted small">Values at the moment they answered.</p><div class="hyp">${hypothesis('A', a)}${hypothesis('B', b)}</div>
    <p class="muted">The program adds RAM[0] to color's evidence and follows whichever feature scores higher. On a tie, it follows color. That is how the neuron program is written, not something Adam learned.</p>`;
}

function hypothesis(name, d) {
  return `<div class="hyp-card ${name === 'A' ? 'kept' : ''}">
    <h4>${name} · RAM[0] = ${fmt(d.preference)}</h4>
    <p>Color: ${Math.abs(d.colorVotes)} ${signed(d.preference)} = <b>${d.colorScore}</b></p>
    <p>Shape: ${Math.abs(d.shapeVotes)} = <b>${d.shapeScore}</b></p>
    <p>${d.tie ? 'Tie, so color decides' : `${cap(d.basis)} scores higher`} → <b>${ACTIONS[d.action]}</b></p></div>`;
}

// After a shared answer where color and shape disagreed, both bytes move toward the feature that was right.
function byteMoves() {
  const f = S.pairFeedback;
  if (!f || !f.a.forecastsDiffered) return '';
  const moved = [['A', f.a], ['B', f.b]].filter(([, x]) => x.preferenceAfter !== x.preferenceBefore)
    .map(([n, x]) => `${n} ${fmt(x.preferenceBefore)} → ${fmt(x.preferenceAfter)}`);
  return moved.length
    ? `This answer also taught them: ${f.a.creditedFeature} was right, so both bytes moved toward ${f.a.creditedFeature} (${moved.join(', ')}).`
    : '';
}

function zeroByteNote() {
  if (!S.split) return '';
  const a = S.learnerA?.preference ?? 0;
  if (a === 0) return 'Adam\'s byte was still 0 when you copied him, so A and B are identical and will always agree. Go back to one Adam and teach him a card where color and shape disagree, then copy him again.';
  return `A has RAM[0] = ${fmt(a)} (${leanText(a)}). B has 0. Their task answers are cleared, and everything else is identical.`;
}

function explainFeedback(fb, short = false) {
  const before = fb.preferenceBefore, after = fb.preferenceAfter;
  if (!fb.forecastsDiffered) {
    return `Color and shape pointed to the same answer, so there was nothing to compare. RAM[0] stays at ${fmt(after)}.`;
  }
  const winner = fb.creditedFeature, loser = winner === 'shape' ? 'color' : 'shape';
  if (after === before) return `${cap(winner)} was right and ${loser} was wrong, but RAM[0] is already at its limit (${fmt(after)}).`;
  const lean = after === 0 ? 'so Adam has no preference again' : `so Adam now favors ${after < 0 ? 'shape' : 'color'}`;
  return `${short ? '' : `${cap(winner)} predicted the right answer and ${loser} did not. `}RAM[0] moved from ${fmt(before)} to <b>${fmt(after)}</b>, ${lean}.`;
}

// ---- Inspector -------------------------------------------------------------------------------

function renderInspector() {
  const blocks = [];
  if (S.split && S.pair) {
    blocks.push(inspectorFor('A · Experience kept', S.pair.a), inspectorFor('B · Experience cleared', S.pair.b));
  } else if (!S.split && S.decision) {
    blocks.push(inspectorFor('Adam', S.decision));
  } else {
    const views = S.split ? [['A', S.learnerA], ['B', S.learnerB]] : [['Adam', S.learner]];
    el.inspector.innerHTML = `<div class="insp-grid">${views.map(([n, v]) => `<div class="insp"><h4>${n}</h4>${meter(v?.preference ?? 0)}</div>`).join('')}</div>
      <p class="muted">Show a card to see the votes, the two forecasts and the decision.</p>${inspectorNote()}`;
    return;
  }
  el.inspector.innerHTML = `<div class="insp-grid">${blocks.join('')}</div>${inspectorNote()}`;
}

function inspectorFor(name, d) {
  return `<div class="insp"><h4>${name}</h4>
    ${meter(d.preference)}
    <table class="mini"><thead><tr><th></th><th>Evidence</th><th>Forecast</th></tr></thead><tbody>
      <tr><th scope="row">Color</th><td>${votes(d.colorVotes)}</td><td>${d.colorVotes === 0 ? 'Stand (no evidence)' : ACTIONS[d.colorForecast]}</td></tr>
      <tr><th scope="row">Shape</th><td>${votes(d.shapeVotes)}</td><td>${d.shapeVotes === 0 ? 'Stand (no evidence)' : ACTIONS[d.shapeForecast]}</td></tr>
    </tbody></table>
    <p class="calc">color ${Math.abs(d.colorVotes)} ${signed(d.preference)} = ${d.colorScore} · shape ${d.shapeScore}
      → ${d.tie ? 'tie → color' : d.basis} → <b>${ACTIONS[d.action]}</b></p>
    <p class="muted small">${d.instructions} VM instructions ran for this prediction (card ${CARDS[d.cue]}, input ${(d.cue >> 1)}${d.cue & 1}).</p></div>`;
}

function meter(value) {
  const cells = [];
  for (let v = -4; v <= 4; v++) cells.push(`<span class="${v === value ? 'on' : ''} ${v === 0 ? 'zero' : ''}">${v === 0 ? '0' : ''}</span>`);
  return `<div class="meter" role="img" aria-label="RAM[0] = ${fmt(value)}, ${leanText(value)}">
    <div class="meter-cells">${cells.join('')}</div>
    <div class="meter-labels"><span>favors shape</span><b>RAM[0] = ${fmt(value)}</b><span>favors color</span></div></div>`;
}

function inspectorNote() {
  return `<p class="muted small">RAM[0] is a signed byte that the program keeps between −4 and +4. It is not a probability. Each copy runs the frozen study program (Anam.L2L, adaptive mode) on a virtual microcontroller. To watch every instruction, register and RAM byte, open <a href="#machine" data-open-machine>The machine, step by step</a>.</p>`;
}

// ---- Log, verdicts, helpers -------------------------------------------------------------------

function record(entry) {
  S.history.unshift(entry);
  S.history.length = Math.min(S.history.length, 6);
}

function renderLog() {
  el.logWrap.hidden = S.history.length === 0;
  el.log.innerHTML = S.history.map(h => {
    const preds = h.predicted.length === 1
      ? `Adam ${ACTIONS[h.predicted[0]]} ${h.predicted[0] === h.desired ? '✓' : '✗'}`
      : `A ${ACTIONS[h.predicted[0]]} ${h.predicted[0] === h.desired ? '✓' : '✗'} · B ${ACTIONS[h.predicted[1]]} ${h.predicted[1] === h.desired ? '✓' : '✗'}`;
    return `<li>${cardSvg(h.cue, 22)}<span>${cap(CARDS[h.cue])}</span><span>${preds}</span><span class="muted">should: ${ACTIONS[h.desired]}</span></li>`;
  }).join('');
}

function setVerdict(node, dog, correct) {
  node.textContent = correct ? '✓ Right' : '✗ Wrong';
  node.className = `verdict ${correct ? 'right' : 'wrong'}`;
  dog.setMood(correct ? 'right' : 'wrong');
}

function clearVerdicts() {
  for (const n of [el.verdictA, el.verdictB]) { n.textContent = ''; n.className = 'verdict'; }
  dogA.setMood(''); dogB.setMood('');
}

function say(text) { el.say.textContent = text; }
const cap = s => s.charAt(0).toUpperCase() + s.slice(1);
const fmt = v => v > 0 ? `+${v}` : v < 0 ? `−${Math.abs(v)}` : '0';
const signed = v => v < 0 ? `− ${Math.abs(v)}` : `+ ${v}`;
const votes = v => `${Math.abs(v)} vote${Math.abs(v) === 1 ? "" : "s"}`;
const leanText = v => v < 0 ? 'favors shape' : v > 0 ? 'favors color' : 'no preference';

function confirmAction(title, text, ok) {
  if (typeof el.dialog.showModal !== 'function') return Promise.resolve(window.confirm(`${title}\n\n${text}`));
  $('confirm-title').textContent = title;
  $('confirm-text').textContent = text;
  $('confirm-ok').textContent = ok;
  el.dialog.showModal();
  return new Promise(resolve => el.dialog.addEventListener('close', () => resolve(el.dialog.returnValue === 'ok'), { once: true }));
}

// ---- Actions ---------------------------------------------------------------------------------

const handlers = {
  'start-guided': () => act(async () => {
    freshStart();
    S.mode = 'guided'; S.step = 0; S.phase = 'idle';
    document.body.classList.add('playing');
  }),
  'to-free': () => act(async () => {
    S.mode = 'free'; S.phase = 'idle';
    document.body.classList.add('playing');
  }),
  'retry': () => boot(),
  'g-show': () => act(() => predictSingle(GUIDED[S.step].cue)),
  'g-show-both': () => act(() => predictPair(GUIDED[S.step].cue)),
  'g-split': () => act(async () => { doSplit(); }),
  'g-rewind': () => act(async () => { doRewind(); S.step++; S.phase = 'idle'; }),
  'g-next': () => act(async () => {
    S.step++; S.phase = 'idle';
    showCard(null); say('');
    if (!S.split) dogA.setMood('');
    else clearVerdicts();
  }),
  'answer': (value) => act(async () => {
    const action = Number(value);
    if (S.split) {
      observePair(action);
      const step = S.mode === 'guided' ? GUIDED[S.step] : null;
      if (step?.ending && S.pairFeedback) {
        S.endings[step.ending] = { a: S.pairFeedback.a.correct, b: S.pairFeedback.b.correct,
          aAction: S.pairFeedback.a.predicted, bAction: S.pairFeedback.b.predicted };
      }
    } else {
      observeSingle(action);
    }
  }),
  'guess': (value) => { if (!S.busy) { S.guess = S.guess === value ? null : value; render(); } },
  'card': (value) => act(() => S.split ? predictPair(Number(value)) : predictSingle(Number(value))),
  'new-rule': async () => {
    if (!await confirmAction('Start a new rule?', 'Adam forgets the answers to the current rule but keeps his learned preference byte, RAM[0]. Think of a new rule and keep teaching.', 'New rule')) return;
    act(async () => { const r = call('newRule'); if (r) { S.learner = r.learner; S.feedback = null; S.decision = null; S.prev = null; showCard(null); dogA.reset(); say(`New rule. RAM[0] is still ${fmt(r.learner.preference)}.`); } });
  },
  'start-over': async () => {
    if (!await confirmAction('Start over?', 'This replaces Adam with a brand-new learner. All his experience, including RAM[0], and any copies are erased.', 'Start over')) return;
    act(async () => { freshStart(); S.mode = 'free'; });
  },
  'free-split': () => act(async () => { doSplit(); }),
  'rewind': async () => {
    if (!await confirmAction('Back to the copy?', 'Both copies return to the moment they were made. A keeps the byte, B has it erased, and everything they learned since is discarded.', 'Go back')) return;
    act(async () => { doRewind(); S.phase = 'idle'; });
  },
  'rejoin': async () => {
    if (!await confirmAction('Back to one Adam?', 'The copies are discarded. You continue with Adam as he was just before you copied him.', 'Back to one Adam')) return;
    act(async () => { const r = call('rejoin'); if (r) { S.split = false; S.learner = r.learner; S.pair = null; S.pairFeedback = null; S.phase = 'idle'; leaveSplitView(); say(''); } });
  },
};

el.controls.addEventListener('click', e => {
  const button = e.target.closest('button[data-act]');
  if (!button || button.disabled) return;
  handlers[button.dataset.act]?.(button.dataset.value);
});

// ---- Boot ------------------------------------------------------------------------------------

async function boot() {
  S.error = null;
  el.status.textContent = 'Waking Adam up…';
  el.status.className = 'runtime';
  render();
  try {
    S.engine = await startLiveEngine();
    el.status.textContent = 'Live learner';
    el.status.title = `The frozen Anam learner on .NET ${S.engine.dotnet}, running in your browser`;
    el.status.classList.add('live');
  } catch (error) {
    S.engine = null;
    S.error = `Adam's learner couldn't start in this browser (${error.message || error}).`;
    el.status.textContent = 'Learner unavailable';
    el.status.classList.add('failed');
  }
  render();
}

$('machine').addEventListener('toggle', () => { if ($('machine').open) renderMachine(); else S.machine?.stop(); });
document.addEventListener('click', e => {
  if (!e.target.closest('[data-open-machine]')) return;
  e.preventDefault();
  $('machine').open = true;
  $('machine').scrollIntoView({ behavior: motion ? 'smooth' : 'auto', block: 'start' });
});

say('');
boot();
