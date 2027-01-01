// Motion Lab, lesson 4. One joint, then two joints that hear the same yes or no. C# runs the joints, measures the
// hand and names what each joint did. This module shows it, passes on the visitor's report and schedules practice.
import { startMotionEngine } from '../engine.js?v=dev';
import { Player, label, num, stage } from './stage.js?v=dev';

const $ = id => document.getElementById(id);
const SIDES = ['left', 'right'], BANDS = ['high', 'low'], JOINTS = ['Shoulder', 'Elbow'];

const S = { api: null, start: null, mode: 'demo', step: -1, moved: false, attempt: null, answer: null, run: 0, wiring: 'D', practice: null };
const view = stage($('jo-stage'), 'Robot reaching with its right arm');
const player = new Player($('jo-player'), { settled: () => { S.moved = true; outcome(); }, changed: () => controls() });

// What to say once each recorded trial has ended. The machine has already confirmed that it equals the record.
const STORY = [
  'No. The shoulder sets 0D aside and will try a random byte instead: BE.',
  'Inside the low band, and the report says yes. BE leads by one. At three it stays.',
  'That was the other band. The test of BE just waits.',
  'BE was right again, but the report was wrong. The lead falls back to zero. One more no and 0D returns.',
  'Now the hand has to land, and that takes both joints. It misses. Both hear the same no, and each tries a new byte: 78 and 72.',
  'Another no. Both bring their old byte back, at the same moment.',
  'Trials 3 to 9 all missed. This one misses too, and opens a new pair: 8D and B1.',
  'A hit! Both leads go up to one. Neither joint knows which of them made the difference.',
  'Another yes. Both leads are at two.',
  'This was the other target. It says nothing about the pair under test, so both wait.',
  'The same again. Both leads stay at two.',
  'The third yes. Each joint keeps its own byte, and together they reach the left target.',
];

function fail(message) {
  $('jo-failed-text').textContent = message;
  $('jo-failed').hidden = !message;
}
function check(res) {
  if (res.ok) return res;
  fail(res.message);
  throw new Error(res.message);
}

// ── On stage ─────────────────────────────────────────────────────────────────────────────────────────────

const steps = () => [...S.start.one.map(t => ({ one: true, ...t })), ...S.start.two.map(t => ({ one: false, ...t }))];
const single = () => S.mode === 'demo' && S.step < S.start.one.length;
const yes = (ok, a = 'Yes', b = 'No') => `<b class="${ok ? 'yes' : 'no'}">${ok ? a : b}</b>`;

function decision(r) {
  const c = b => `<code>${b}</code>`;
  return {
    deaf: () => 'Hears nothing, changes nothing.',
    keep: () => `Keeps ${c(r.to)}.`,
    try: () => `Sets ${c(r.from)} aside and tries ${c(r.to)}.`,
    count: () => `Counts ${r.heard ? 'up' : 'down'}. Lead ${r.after.lead} of 3.`,
    wait: () => 'Waits. This was the other target.',
    accept: () => `Lead 3 of 3. ${c(r.to)} stays.`,
    restore: () => `Drops ${c(r.from)} and brings ${c(r.to)} back.`,
    stuck: () => `The test is lost, but ${c(r.to)} stays.`,
  }[r.event]();
}
// One card per joint: the byte it used, the one waiting behind it, the lead, and then its decision.
function card(k, attempt, report) {
  const now = report && S.moved ? report.after : attempt.joints[k], testing = now.testing != null;
  const names = single() ? ['the high band', 'the low band'] : ['left', 'right'];
  return `<div class="jo-card"><b>${JOINTS[k]}</b>
    <dl><div><dt>used</dt><dd><code>${attempt.command[k]}</code></dd></div>
      <div><dt>on trial</dt><dd>${testing ? `<code>${now.bytes[now.testing]}</code> <small>for ${names[now.testing]}</small>` : '–'}</dd></div>
      <div><dt>set aside</dt><dd>${testing ? `<code>${now.old}</code>` : '–'}</dd></div>
      <div><dt>lead</dt><dd>${testing ? `<span role="img" aria-label="${now.lead} of 3">${'●'.repeat(now.lead)}${'○'.repeat(3 - now.lead)}</span>` : '–'}</dd></div></dl>
    <p>${report && S.moved ? decision(report) : '&nbsp;'}</p></div>`;
}
function split(attempt, said, reports) {
  const n = attempt.joints.length;
  $('jo-split').className = `jo-split n${n}`;
  $('jo-split').innerHTML = `<div class="jo-said">${said == null || !S.moved ? 'Did it work? …' : `Did it work? ${yes(said)}`}</div>
    <div class="jo-wires" aria-hidden="true">${'<i></i>'.repeat(n)}</div>${attempt.joints.map((_, k) => card(k, attempt, reports?.[k])).join('')}`;
}
function gauge(a) {
  const { bands, width } = S.start, at = v => 10 + v * 300 / 255, goal = bands[a.cue];
  $('jo-gauge').hidden = !single();
  if (!single()) return;
  $('jo-gauge').innerHTML = `<svg viewBox="0 0 320 46" role="img" aria-label="Shoulder angle reading. The ${BANDS[a.cue]} band runs from ${goal - width} to ${goal + width}.${S.moved ? ` The reading is ${a.sensor}.` : ''}">
    <line x1="10" x2="310" y1="24" y2="24"/>${bands.map((b, i) => `<rect class="${i === a.cue ? 'on' : ''}" x="${at(b - width)}" y="15" width="${2 * width * 300 / 255}" height="18" rx="4"/><text x="${at(b)}" y="44">${BANDS[i]} band</text>`).join('')}
    ${S.moved ? `<path d="M${at(a.sensor)} 12l-5 -8h10Z"/><line class="mark" x1="${at(a.sensor)}" x2="${at(a.sensor)}" y1="10" y2="34"/>` : ''}</svg>`;
}
const current = () => S.mode === 'own' ? { attempt: S.attempt, said: null, joints: null } : steps()[Math.max(0, S.step)];

function outcome() {
  const t = current(), a = t.attempt;
  view.result.innerHTML = !S.moved ? '' : single()
    ? `${yes(a.hit, 'In the band.', 'Outside the band.')} The shoulder reads ${a.sensor}. The ${BANDS[a.cue]} band is ${S.start.bands[a.cue] - S.start.width} to ${S.start.bands[a.cue] + S.start.width}.`
    : `${yes(a.hit, 'The hand is on target.', 'The hand missed.')} It ended ${a.distance} cm from the center. Within ${S.start.radius} cm counts.`;
  if (S.moved && S.mode === 'demo' && t.said !== a.hit) view.result.innerHTML += ` <b>The report says ${t.said ? 'yes' : 'no'} anyway.</b>`;
  view.result.className = 'mo-result';
  gauge(a);
  split(a, t.said, t.joints);
}
function put() {
  const a = current().attempt;
  S.moved = false;
  const goal = single() ? `${BANDS[a.cue]} band` : `${SIDES[a.cue]} target`;
  view.title.textContent = `Asked for the ${goal}`;
  view.label.innerHTML = S.mode === 'own' ? label('Your test', `A copy of start 01, attempt ${a.number}. Only you report.`)
    : label('Recorded run', single() ? `ANAM-037 · start 02 · attempt ${a.number}` : `ANAM-038 · start 01 · trial ${a.number}`);
  view.bot.ring(single() ? null : S.start.goals[a.cue], S.start.radius);
  player.show([[view, a]]);
  outcome();
  path();
}

// ── The path ─────────────────────────────────────────────────────────────────────────────────────────────

function go(step) {
  Object.assign(S, { mode: 'demo', step, answer: null });
  put();
  player.play();
}
function main() {
  if (S.mode === 'own') return;
  S.step + 1 < STORY.length ? go(S.step + 1) : own();
}
function own() {
  Object.assign(S, { mode: 'own', answer: null, attempt: check(S.api.jointsJudge()).attempt });
  put();
  player.play();
}
function report(good) {
  if (S.mode !== 'own' || !S.moved) return;
  const cue = S.attempt.cue;
  S.answer = check(S.api.jointsReport(good)).answer;
  next(cue);
}
function next(target) {
  S.attempt = check(S.api.jointsNext(target)).attempt;
  put();
  player.play();
}
function say() {
  if (S.mode === 'own') {
    const r = S.answer?.joints[0];
    if (!r) return S.attempt.cue === 1 ? 'The right target still uses the old pair. A report about it does not count for the pair under test.' : player.busy ? 'The same robot, right before trial 15. Its new pair leads by two.' : 'Be the judge. One more yes and both joints keep this pair. Three times no and it is gone.';
    const what = { keep: 'Both keep what they have.', try: 'Both try a new byte.', count: `Both count it. The lead is ${r.after.lead}.`, wait: 'Both wait. They are testing bytes for the other target.', accept: 'Both keep their new byte.', restore: 'Both bring their old byte back.' }[r.event];
    return `You said ${S.answer.said ? 'yes' : 'no'}${S.answer.true ? '' : `, but the hand had ${S.answer.said ? 'missed' : 'landed'}`}. ${what}`;
  }
  if (S.step < 0) return 'One joint first. The shoulder stores one byte for each target. It never learns where a target is. All it hears is yes or no.';
  if (player.busy) return single() ? 'The shoulder moves. Then it hears one word.' : 'Shoulder and elbow move. Then both hear the same word.';
  return STORY[S.step];
}
function controls() {
  if (!S.start) return;
  const busy = player.busy, mine = S.mode === 'own', m = $('jo-main'), list = steps(), after = list[S.step + 1];
  m.hidden = mine;
  m.disabled = false;
  m.setAttribute('aria-disabled', String(busy));
  m.textContent = !after ? 'Be the judge' : after.one ? `Watch attempt ${after.attempt.number}` : S.step === S.start.one.length - 1 ? 'Now try two joints' : `Watch trial ${after.attempt.number}`;
  $('jo-verdict').hidden = $('jo-more').hidden = !mine;
  for (const id of ['jo-yes', 'jo-no']) $(id).setAttribute('aria-disabled', String(busy || !S.moved));
  for (const b of [...$('jo-more').children, ...$('jo-path').children]) b.setAttribute('aria-disabled', String(busy));
  if (mine) $('jo-target').textContent = `Ask for the ${SIDES[1 - S.attempt.cue]} target`;
  $('jo-say').textContent = say();
}
function path() {
  const n = S.start.one.length, mine = S.mode === 'own';
  const step = (text, on, run) => {
    const b = Object.assign(document.createElement('button'), { type: 'button', textContent: text });
    b.setAttribute('aria-pressed', String(on));
    b.onclick = () => { if (!player.busy) run(); };
    return b;
  };
  $('jo-path').replaceChildren(step('One joint', single(), () => go(0)), step('Two joints', !mine && !single(), () => go(n)), step('You judge', mine, own));
}

// ── Practice ─────────────────────────────────────────────────────────────────────────────────────────────

const WIRING = {
  D: ['Elbow muted', 'The elbow hears nothing, so it keeps its two birth bytes forever. Only the shoulder can learn.', 'A muted elbow can still be lucky: if its birth byte happens to fit, the shoulder alone can find a target.'],
  F: ['Elbow scrambled', 'The elbow hears yes or no as often as before, but each one is picked at random from the last 32 reports. It rarely tells it about this attempt.', 'Now the two joints test and decide at different times. Each one changes while the other is being tested.'],
  G: ['No rolling back', 'Both joints hear the same report. But when a test is lost, the new byte stays instead of the old one coming back.', 'Both still move in step, but a bad byte can replace a good one.'],
};
function choose(w) {
  S.wiring = w;
  for (const b of $('jo-wirings').children) b.setAttribute('aria-pressed', String(b.dataset.wiring === w));
  $('jo-wiring-note').textContent = WIRING[w][1];
  halt('');
  S.practice = null;
  practiceView();
}
function practiceView() {
  const p = S.practice;
  practiceButtons(false);
  if (!p) { $('jo-practice-body').innerHTML = $('jo-trace').innerHTML = ''; return; }
  const names = ['Same report for both', WIRING[S.wiring][0]], part = p.partEnd / 2 ** (p.switched ? 1 : 0);
  const exam = e => e ? `${e.targets.map((t, i) => `${SIDES[i]} ${yes(t, 'reached', 'missed')}`).join(', ')}` : 'At the end';
  const row = (s, i) => `<tr><th scope="row">${names[i]}</th><td>${s.window ? Math.round(100 * s.hits / s.window) + '%' : '–'}</td><td>${num(s.onlyOneTesting)}</td><td>${exam(s.exam)}</td><td>${s.exam ? `<code>${s.exam.shoulder.join(' ')}</code> / <code>${s.exam.elbow.join(' ')}</code>` : '–'}</td></tr>`;
  const match = !p.partDone ? '' : p.sides.every(s => s.exam.matchesRecord) ? 'Both machines equal the recorded ones, byte for byte.' : 'These machines differ from the recorded ones. Please report this.';
  $('jo-practice-body').innerHTML = `<p class="small"><span class="badge guided">Live run</span> ANAM-038 · start ${$('jo-start').value}${p.switched ? ' · targets switched' : ''} · trial ${num(p.trial)} of ${num(p.partEnd)}</p>
    <progress max="${part}" value="${p.trial - (p.partEnd - part)}" aria-label="Progress of this part"></progress>
    <div class="mo-scroll"><table class="mo-table"><thead><tr><th></th><th scope="col">Hits in the last 192 practice trials</th><th scope="col">Trials with only one joint testing</th><th scope="col">Exam, learning off</th><th scope="col">Stored bytes, shoulder / elbow</th></tr></thead><tbody>${p.sides.map(row).join('')}</tbody></table></div>
    ${p.partDone ? `<p>${WIRING[S.wiring][2]}</p><p class="small">${match}</p>` : ''}`;
  if (p.sides[1].trace && !$('jo-trace').innerHTML) trace(p.sides, names);
}
// The first eight trials in slow motion, before the numbers start to run.
function trace(sides, names) {
  const cell = r => `<td>${r.heard == null ? '<span class="muted">nothing</span>' : yes(r.heard)}<br><span class="small">${decision(r)}</span></td>`;
  const row = (t, i) => { const o = sides[1].trace[i]; return `<tr><th scope="row">${t.number}<br><span class="small muted">${SIDES[t.cue]}</span></th>${cell(t.joints[0])}${cell(t.joints[1])}${cell(o.joints[0])}${cell(o.joints[1])}</tr>`; };
  $('jo-trace').innerHTML = `<h3 class="mo-h3">The first eight trials, joint by joint</h3><div class="mo-scroll"><table class="mo-table jo-table">
    <thead><tr><th rowspan="2" scope="col">Trial</th><th colspan="2" scope="colgroup">${names[0]}</th><th colspan="2" scope="colgroup">${names[1]}</th></tr><tr>${'<th scope="col">Shoulder heard</th><th scope="col">Elbow heard</th>'.repeat(2)}</tr></thead>
    <tbody>${sides[0].trace.map(row).join('')}</tbody></table></div>`;
}
function practiceButtons(running) {
  const p = S.practice, b = $('jo-practice');
  b.hidden = running;
  b.disabled = !S.start;
  $('jo-stop').hidden = !running;
  for (const x of $('jo-wirings').children) x.disabled = running;
  $('jo-start').disabled = running;
  b.textContent = !p ? 'Practice 1,536 times' : p.finished ? 'Practice again from birth' : p.partDone ? 'Switch the targets, 1,536 more' : 'Keep going';
}
async function practice() {
  const run = ++S.run;
  if (!S.practice || S.practice.finished) {
    $('jo-trace').innerHTML = '';
    S.practice = check(S.api.jointsPracticeStart($('jo-start').value, S.wiring)).practice;
  }
  $('jo-practice-note').textContent = '';
  do {
    S.practice = check(S.api.jointsPractice(40)).practice;
    practiceView();
    practiceButtons(!S.practice.partDone);
    await new Promise(r => setTimeout(r));
    if (run !== S.run) return;
  } while (!S.practice.partDone);
}
function halt(message) {
  S.run++;
  $('jo-practice-note').textContent = message;
  practiceButtons(false);
}

// ── Loading ──────────────────────────────────────────────────────────────────────────────────────────────

async function begin() {
  fail('');
  const status = $('jo-status');
  try {
    S.api ??= await startMotionEngine();
    const res = S.api.jointsOpen();
    if (!res.ok) throw new Error(res.message);
    Object.assign(S, { start: res.start, mode: 'demo', step: -1, answer: null });
    put();
    $('jo-split').innerHTML = '';
    controls();
    practiceButtons(false);
    $('joints-lab').removeAttribute('aria-busy');
    status.textContent = 'Running in your browser';
    status.className = 'runtime live';
  } catch (e) {
    console.error(e);
    status.textContent = 'Not running';
    status.className = 'runtime failed';
    $('jo-say').textContent = 'The robot is not available right now.';
    fail(/recorded/i.test(e.message) ? e.message : 'The machine could not start. Check your connection and try again.');
  }
}

const free = run => () => { if (S.start && !player.busy) run(); };
$('jo-retry').onclick = () => S.api ? begin() : location.reload();
$('jo-main').onclick = free(main);
$('jo-yes').onclick = free(() => report(true));
$('jo-no').onclick = free(() => report(false));
$('jo-target').onclick = free(() => { next(1 - S.attempt.cue); });
$('jo-reset').onclick = free(own);
$('jo-wirings').onclick = e => { const b = e.target.closest('button'); if (b) choose(b.dataset.wiring); };
$('jo-start').onchange = () => choose(S.wiring);
$('jo-practice').onclick = () => practice().catch(e => { console.error(e); halt('The run stopped because of an error.'); });
$('jo-stop').onclick = () => halt(`Stopped at trial ${num(S.practice.trial)}. It was not finished.`);
choose('D');

// Leaving stops the animation and pauses practice. Coming back keeps what was on the page.
export const lesson = {
  enter() { if (!S.start) begin(); },
  leave() {
    if (player.busy) player.finish();
    if (!$('jo-stop').hidden) halt(`Stopped at trial ${num(S.practice.trial)}, when you left this lesson.`);
  },
};
