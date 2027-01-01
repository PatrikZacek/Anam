// Motion Lab, lesson 2. Switching the signs is one flag handed to the scoring in C#. The robot never receives it.
// This module asks, draws and explains. It never decides whether a hand or a task counts.
import { startMotionEngine } from '../engine.js?v=dev';
import { Robot } from './robot.js?v=dev';
import { Player, label, stage } from './stage.js?v=dev';

const $ = id => document.getElementById(id);
const DATA = { '01': 'data/signs-01.json?v=dev', '02': 'data/signs-02.json?v=dev' };
const SIGNS = ['Moon', 'Sun'], MOVES = ['Cross', 'Open'], JOINTS = ['Left shoulder', 'Left elbow', 'Right shoulder', 'Right elbow'];
const PARTS = ['Choosing the move', 'The movements', 'Both'];
const ICON = [
  '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M19 15.5A8.5 8.5 0 0 1 9 4.5a8 8 0 1 0 10 11Z"/></svg>',
  '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="5"/><path class="rays" d="M12 1.5v3M12 19.5v3M1.5 12h3M19.5 12h3M4.6 4.6l2.1 2.1M17.3 17.3l2.1 2.1M19.4 4.6l-2.1 2.1M6.7 17.3l-2.1 2.1"/></svg>',
];

const S = { api: null, start: null, step: 'first', cue: 0, switched: false, after: false, side: 'with', guess: null, last: null, direct: null, practice: null, trial: 0, practicing: false, load: 0, run: 0, moves: [] };
const view = { one: stage($('si-one'), 'Robot answering a sign'), other: stage($('si-other'), 'The same robot doing the other move') };
const player = new Player($('si-player'), { settled: pairs => pairs.forEach(([v, p]) => settle(v, p)), changed: () => controls() });

const needed = cue => S.switched ? 1 - cue : cue;
const targets = plan => [S.moves[plan].left.planned, S.moves[plan].right.planned];
const bits = hex => { const b = parseInt(hex, 16).toString(2).padStart(8, '0'); return `<span class="si-bits" aria-label="bits ${b}">${b.slice(0, 4)} ${b.slice(4, 7)}<b>${b[7]}</b></span>`; };
const tick = (ok, text) => `<li class="${ok ? 'yes' : 'no'}"><span aria-hidden="true">${ok ? '✓' : '✗'}</span> ${text}</li>`;

function fail(message) {
  $('si-failed-text').textContent = message;
  $('si-failed').hidden = !message;
}
function check(res) {
  if (res.ok) return res;
  fail(res.message);
  throw new Error(res.message);
}
function probe(res) {
  const p = check(res).probe;
  if (!p.stateUnchanged) {
    // Nothing on the page can be trusted now. The lesson closes, and "Try again" or coming back opens it anew.
    S.start = S.last = S.direct = null;
    $('si-main').disabled = true;
    $('si-more').hidden = true;
    $('si-status').textContent = 'Not running';
    $('si-status').className = 'runtime failed';
    fail('The recorded machine changed during a test, so the result is not shown.');
    throw new Error('state');
  }
  return p;
}

// ── On stage ─────────────────────────────────────────────────────────────────────────────────────────────

const robot = () => `ANAM-039 · with a planner · start ${S.start.id}`;
const source = () => S.after
  ? label('Your test', `ANAM-039 · start ${S.start.id} · then 128 live trials, signs switched`)
  : label('Recorded run', `${robot()} · after 3,072 trials`);

function put(v, p) {
  v.title.textContent = p.cue == null ? `Told to do ${MOVES[p.plan]}` : `Saw ${SIGNS[p.cue]}`;
  v.label.innerHTML = p.cue == null ? label('Your test', `The planner was not asked. Robot from ${S.after ? 'after' : 'before'} practice.`) : source();
  v.bot.aim(p.cue == null ? null : targets(needed(p.cue)));
  v.bot.plan(targets(p.plan));
  v.sources.innerHTML = p.cue == null
    ? `<span class="mo-source">Plan ${p.plan}, <b>${MOVES[p.plan]}</b>, sent straight to the joints</span>`
    : `<span class="mo-source memory">Planner says <code>${p.plannerByte}</code> ${bits(p.plannerByte)} → plan ${p.plan}, <b>${MOVES[p.plan]}</b></span>`;
  v.result.textContent = '';
  v.result.className = 'mo-result';
}
function settle(v, p) {
  const hand = (h, name) => tick(h.followedPlan, `${name} hand ${h.followedPlan ? 'followed the plan' : 'missed the plan'}`);
  v.result.innerHTML = `<ul class="si-ticks">${hand(p.left, 'Left')}${hand(p.right, 'Right')}${
    p.cue == null ? '' : tick(p.hit, p.hit ? 'Task done' : `Task missed. ${SIGNS[p.cue]} needs ${MOVES[needed(p.cue)]}`)}</ul>`;
}
function stageUp(...attempts) {
  const two = attempts.length > 1, views = [view.one, view.other];
  $('si-other').hidden = $('si-tabs').hidden = !two;
  $('si-stages').classList.toggle('two', two);
  side(two ? S.side : 'with');
  attempts.forEach((p, i) => put(views[i], p));
  player.show(attempts.map((p, i) => [views[i], p]));
}
function side(name) {
  S.side = $('si-stages').dataset.side = name;
  for (const b of $('si-tabs').children) b.setAttribute('aria-pressed', String(b.dataset.side === name));
}

function show(cue) {
  S.cue = cue;
  $('si-legend').firstElementChild.hidden = false;
  S.direct = null;
  S.last = probe(S.api.signsAsk(cue, S.switched, S.after));
  stageUp(S.last);
  signs();
  player.play();
}
function direct() {
  $('si-legend').firstElementChild.hidden = true;
  S.last = null;
  S.direct = [0, 1].map(plan => probe(S.api.signsDirect(plan, S.after)));
  stageUp(...S.direct);
  signs();
  player.play();
}
function flip() {
  S.switched = !S.switched;
  if (S.last) show(S.cue); else signs();
}

// ── The path through the lesson ──────────────────────────────────────────────────────────────────────────

const actions = {
  first: () => { S.step = 'second'; show(0); },
  second: () => { S.step = 'switch'; show(1); },
  // The old result was scored under the old rule, so it leaves the stage together with that rule.
  switch: () => { S.step = 'repeat'; S.switched = true; idle(0); },
  repeat: () => { S.step = 'direct'; show(0); },
  direct: () => { S.step = 'practice'; direct(); },
  practice: () => practice(),
  check: () => { S.step = 'free'; show(0); },
  free: () => show(1 - S.cue),
};
const TEXT = { first: 'Show Moon', second: 'Show Sun', switch: 'Switch the signs', repeat: 'Show Moon again', direct: 'Test the moves directly', practice: 'Practice 128 more times', check: 'Show Moon after practice' };

function say() {
  const p = S.last, d = S.direct;
  if (S.practicing) return 'Practicing with the switched signs. The robot only hears how each attempt went.';
  if (player.busy) return d ? 'Both moves, straight to the joints. Nobody asks the planner.' : `${SIGNS[S.cue]}, please.`;
  switch (S.step) {
    case 'first': return 'This robot practiced two signs 3,072 times. Moon asks for Cross, Sun asks for Open.';
    case 'second': return `${SIGNS[p.cue]} ${p.hit ? 'works. Both hands landed where it needs them.' : 'was missed.'} Now show it Sun.`;
    case 'switch': return `${SIGNS[p.cue]} ${p.hit ? 'works too.' : 'was missed.'} Now switch what the signs ask for. The robot won’t be told.`;
    case 'repeat': return 'Moon now asks for Open, and Sun for Cross. Only the answer key changed. The robot is exactly the same.';
    case 'direct': return 'Both hands did exactly what the robot planned. Why did it miss? Skip the signs and test its two moves.';
    case 'practice': return 'Both moves still work. So which part has to change before the signs work again?';
    case 'check': return 'Practice is done. Show it Moon again.';
  }
  if (d) return `${d.every(x => x.left.followedPlan && x.right.followedPlan) ? 'Both moves work.' : 'At least one hand missed its plan.'} That says nothing yet about picking the right one.`;
  const same = S.practice.results[0].jointBytesChanged === 0;
  if (p.hit && S.after && S.switched) return `${SIGNS[p.cue]} works again. ${same ? 'The robot changed its choice and kept its movements.' : 'The choice changed. Some joint bytes did too, and both movements still work.'}${S.guess == null ? '' : S.guess === 0 ? ' You called it.' : ' You guessed differently. See below.'} Show the other sign, or look at what changed below.`;
  if (p.hit) return `${SIGNS[p.cue]} works. This robot and these signs agree.`;
  return `${p.left.followedPlan && p.right.followedPlan ? 'Right movement, wrong choice.' : 'A hand missed its plan.'} ${S.after ? 'This robot has relearned the switched signs' : 'This robot only knows the original signs'}, and you are asking for ${S.switched ? 'the switched' : 'the original'} ones.`;
}
function controls() {
  if (!S.start) return;
  const busy = player.busy || S.practicing, main = $('si-main');
  main.textContent = TEXT[S.step] ?? `Show ${SIGNS[1 - S.cue]}`;
  main.disabled = false;
  main.setAttribute('aria-disabled', String(busy));
  $('si-progress').hidden = !S.practicing;
  $('si-guess').hidden = S.step !== 'practice' || busy;
  $('si-more').hidden = S.step !== 'free';
  $('si-switch').textContent = S.switched ? 'Switch the signs back' : 'Switch the signs';
  for (const b of $('si-more').querySelectorAll('button')) b.disabled = busy;
  for (const b of $('si-more').querySelectorAll('[data-after]')) b.setAttribute('aria-pressed', String(!!b.dataset.after === S.after));
  for (const b of $('si-signs').children) b.setAttribute('aria-disabled', String(busy));
  $('si-say').textContent = say();
}

// The two signs, each with the move that counts as right for it at the moment.
function signs() {
  for (const b of $('si-signs').children) {
    const cue = Number(b.dataset.cue), plan = needed(cue);
    b.setAttribute('aria-pressed', String(!!S.last && S.step !== 'repeat' && cue === S.cue));
    b.setAttribute('aria-label', `Show ${SIGNS[cue]}. It asks for ${MOVES[plan]}.`);
    b.querySelector('small').innerHTML = `asks for <b>${MOVES[plan]}</b>`;
    b.querySelector('.to').replaceChildren(S.moves[plan].small.cloneNode(true));
    b.classList.toggle('switched', S.switched);
  }
}
function buildSigns() {
  $('si-signs').replaceChildren(...SIGNS.map((name, cue) => {
    const b = Object.assign(document.createElement('button'), { type: 'button', innerHTML: `<span class="si-icon">${ICON[cue]}</span><span class="si-name">${name}<small></small></span><span class="to"></span>` });
    b.dataset.cue = cue;
    b.onclick = () => {
      if (!S.start || player.busy || S.practicing) return;
      // Before the free part, a click on a sign follows the suggested one. Switching must not be skipped over.
      if (['first', 'repeat', 'check'].includes(S.step)) S.step = { first: 'second', repeat: 'direct', check: 'free' }[S.step];
      else if (S.step === 'second' && cue === 1) S.step = 'switch';
      show(cue);
    };
    return b;
  }));
  $('si-guess').replaceChildren(Object.assign(document.createElement('span'), { className: 'small muted', textContent: 'Your guess, if you like:' }),
    ...PARTS.map((text, i) => {
      const b = Object.assign(document.createElement('button'), { type: 'button', className: 'chip', textContent: text });
      b.onclick = () => { S.guess = S.guess === i ? null : i; guesses(); };
      return b;
    }));
}
const guesses = () => [...$('si-guess').querySelectorAll('button')].forEach((b, i) => { b.classList.toggle('on', S.guess === i); b.setAttribute('aria-pressed', String(S.guess === i)); });

// ── Practice ─────────────────────────────────────────────────────────────────────────────────────────────

async function practice() {
  const run = ++S.run;
  S.practicing = true;
  S.switched = true;
  $('si-progress').value = 0;
  check(S.api.signsPracticeStart());
  controls();
  let p;
  do {
    await new Promise(r => setTimeout(r, 16));
    if (run !== S.run) return;
    p = check(S.api.signsPractice(25)).practice;
    $('si-progress').value = p.trial;
  } while (!p.finished);
  S.practicing = false;
  Object.assign(S, { practice: p, after: true, step: 'check', trial: Math.max(0, p.trials.findIndex(t => disagree(t) && t.event === 'try' && t.leftSignal && t.rightSignal)) });
  idle(0);
  changed();
  trial();
}
function cancel() {
  S.run++;
  if (!S.practicing) return;
  S.practicing = false;
  S.api.signsPracticeStop();
}

const disagree = t => t.reward !== t.leftSignal || t.reward !== t.rightSignal;

function changed() {
  const [a, g, c] = S.practice.results, mark = (now, old) => `<code class="${now !== old ? 'changed' : ''}">${now}</code>`;
  const pair = (list, k, old) => `${mark(list[2 * k], old?.[2 * k] ?? list[2 * k])} ${mark(list[2 * k + 1], old?.[2 * k + 1] ?? list[2 * k + 1])}`;
  const same = a.jointBytesChanged === 0, all = S.practice.results.every(r => r.matchesRecord);
  const row = (name, r) => `<tr><th scope="row">${name}</th><td>${r.solvedBefore} of 2</td><td>${r.solvedSwapped} of 2</td><td><b>${r.solvedAfter} of 2</b></td><td>${r.jointBytesChanged} of 8</td></tr>`;
  $('si-changed').innerHTML = `
    <p>${same ? 'Only the planner’s stored bytes are different. All eight joint bytes are the same as before the switch.' : `The planner changed its choice. ${a.jointBytesChanged} of the eight joint bytes are different too, and ${a.movementsAfter === 4 ? 'both movements still work' : 'not every movement works'}.`}</p>
    <div class="mo-scroll"><table class="mo-table">
      <thead><tr><th scope="col">Stored in</th><th scope="col">Before practice</th><th scope="col">After 128 trials</th></tr></thead><tbody>
      ${SIGNS.map((s, i) => `<tr><th scope="row">Planner, for ${s}</th><td><code>${a.before.planner[i]}</code> ${bits(a.before.planner[i])} ${MOVES[parseInt(a.before.planner[i], 16) & 1]}</td><td>${mark(a.after.planner[i], a.before.planner[i])} ${bits(a.after.planner[i])} ${MOVES[parseInt(a.after.planner[i], 16) & 1]}</td></tr>`).join('')}
      ${JOINTS.map((j, k) => `<tr><th scope="row">${j} <span class="muted small">Cross, Open</span></th><td>${pair(a.before.joints, k)}</td><td>${pair(a.after.joints, k, a.before.joints)}</td></tr>`).join('')}
      <tr><th scope="row">Signs solved, learning off</th><td>${a.solvedBefore} of 2, then ${a.solvedSwapped} of 2 once switched</td><td><b>${a.solvedAfter} of 2</b></td></tr>
      <tr><th scope="row">Hands that follow the plan, both moves</th><td>4 of 4</td><td><b>${a.movementsAfter} of 4</b></td></tr>
    </tbody></table></div>
    <p class="small muted">Only the last bit of the planner’s byte picks the move: 0 is Cross, 1 is Open. The joint rows hold one byte for each move. These exams roll back any change still under test. With the one under test left in, the robot would solve ${a.hitsWithTestsActive / 2} of 2 after practice.</p>
    <h3 class="mo-h3">Two other robots on the same schedule</h3>
    <div class="mo-scroll"><table class="mo-table">
      <thead><tr><th scope="col">Robot, start ${S.start.id}</th><th scope="col">Signs solved before</th><th scope="col">Right after the switch</th><th scope="col">128 trials later</th><th scope="col">Joint bytes changed</th></tr></thead><tbody>
      ${row('This one: a planner, a separate signal for each arm', a)}
      ${row('No planner, each arm compared with the correct target', g)}
      ${row('A planner, one shared success signal', c)}
    </tbody></table></div>
    <p>Without a planner, the joints themselves hold what each sign means, so they have to relearn their movements. ${c.solvedBefore === 0 ? 'The robot with one shared signal never learned the first signs in this start, so here it shows only how hard that signal is to learn from.' : 'The robot with one shared signal answers a different question: what happens when nobody can tell which part went wrong.'}</p>
    <p class="small"><span class="badge guided">Live run</span> ${all ? 'All three exams equal the recorded ones, byte for byte.' : 'These exams differ from the recorded ones. Please report this.'}</p>`;
  $('si-changed').hidden = false;
  $('si-changed-empty').hidden = true;
  $('trial').hidden = false;
}

const EVENT = {
  try: (t, s) => `It had nothing under test, so it tries a new byte for ${s}: <code>${t.from}</code> becomes <code>${t.to}</code>.`,
  accept: (t, s) => `That was enough good news. It keeps the new byte for ${s}, <code>${t.to}</code>.`,
  restore: (t, s) => `More bad news than good. It puts the old byte for ${s} back: <code>${t.from}</code> becomes <code>${t.to}</code>.`,
  count: (t, s) => `It is testing a new byte for ${s} and counts this report. Good reports lead by ${t.lead}. At 3 the byte stays.`,
  wait: (t, s) => `It is testing a byte for the other sign, so this report about ${s} changes nothing.`,
  keep: () => 'Nothing is under test and the news is good, so it changes nothing.',
};
function trial() {
  const list = S.practice.trials, t = list[S.trial], sign = SIGNS[t.cue], ear = ok => `<b class="${ok ? 'yes' : 'no'}">${ok ? 'It worked' : 'It missed'}</b>`;
  $('si-count').textContent = `Trial ${t.number} of ${list.length}`;
  $('si-prev').disabled = S.trial === 0;
  $('si-following').disabled = S.trial === list.length - 1;
  const wrong = [t.reward !== t.hit && 'the planner', t.leftSignal !== t.leftFollowed && 'the left arm', t.rightSignal !== t.rightFollowed && 'the right arm'].filter(Boolean);
  $('si-trial').innerHTML = `
    <p>The robot saw <b>${sign}</b>. The planner answered <code>${t.plannerByte}</code> ${bits(t.plannerByte)}, so it planned <b>${MOVES[t.plan]}</b>. ${sign} needed ${MOVES[1 - t.cue]}.</p>
    <div class="mo-scroll"><table class="mo-table"><thead><tr><th scope="col">Who</th><th scope="col">What happened</th><th scope="col">What it heard</th></tr></thead><tbody>
      <tr><th scope="row">Planner</th><td>${t.hit ? 'The task worked' : 'The task was missed'}</td><td>${ear(t.reward)}</td></tr>
      <tr><th scope="row">Left arm</th><td>The hand ${t.leftFollowed ? 'followed' : 'missed'} the plan</td><td>${ear(t.leftSignal)}</td></tr>
      <tr><th scope="row">Right arm</th><td>The hand ${t.rightFollowed ? 'followed' : 'missed'} the plan</td><td>${ear(t.rightSignal)}</td></tr>
    </tbody></table></div>
    <p><b>What the planner did:</b> ${EVENT[t.event](t, sign)}</p>
    ${wrong.length ? `<p class="small">This time the report to ${wrong.join(' and ')} was wrong. That is the noise.</p>` : ''}
    ${disagree(t) ? '' : '<p class="small muted">All three heard the same thing here.</p>'}`;
}

// ── Loading ──────────────────────────────────────────────────────────────────────────────────────────────

// The robot in its first pose, before it is asked anything.
function idle(cue) {
  S.cue = cue;
  $('si-legend').firstElementChild.hidden = false;
  S.last = S.direct = null;
  const p = S.moves[0];
  stageUp({ ...p, cue: null });
  view.one.title.textContent = S.after ? 'The robot after practice' : 'A robot that learned two signs';
  view.one.label.innerHTML = source();
  view.one.sources.textContent = '';
  view.one.bot.aim(targets(needed(cue)));
  view.one.bot.plan(null);
  signs();
  controls();
}
async function open(id) {
  const load = ++S.load;
  cancel();
  player.stop();
  S.start = null;
  $('signs-lab').setAttribute('aria-busy', 'true');
  $('si-main').disabled = true;
  const answer = await fetch(new URL(DATA[id], import.meta.url));
  if (!answer.ok) throw new Error('The recorded example could not be downloaded.');
  const file = await answer.text();
  if (load !== S.load) return;
  const res = S.api.signsOpen(id, file);
  if (!res.ok) throw new Error(res.message);
  S.start = res.start;
  S.moves = [0, 1].map(plan => {
    const p = probe(S.api.signsDirect(plan, false)), bot = new Robot('', { small: true });
    bot.svg.setAttribute('aria-hidden', 'true');
    bot.pose(p.frames[20]);
    return { ...p, small: bot.svg };
  });
  Object.assign(S, { step: 'first', switched: false, after: false, guess: null, practice: null, side: 'with' });
  $('si-changed').hidden = $('trial').hidden = true;
  $('si-changed-empty').hidden = false;
  guesses();
  idle(0);
  $('signs-lab').removeAttribute('aria-busy');
  $('si-start').value = id;
}
async function begin(id = $('si-start').value) {
  fail('');
  const status = $('si-status');
  try {
    S.api ??= await startMotionEngine();
    await open(id);
    status.textContent = 'Running in your browser';
    status.className = 'runtime live';
  } catch (e) {
    console.error(e);
    status.textContent = 'Not running';
    status.className = 'runtime failed';
    $('si-say').textContent = 'The robot is not available right now.';
    fail(/recorded|download/i.test(e.message) ? e.message : 'The machine could not start. Check your connection and try again.');
  }
}

buildSigns();
$('si-retry').onclick = () => S.api ? begin() : location.reload();
$('si-main').onclick = () => { if (S.start && !player.busy && !S.practicing) Promise.resolve(actions[S.step]()).catch(e => { console.error(e); cancel(); controls(); }); };
$('si-more').onclick = e => {
  const b = e.target.closest('[data-after]');
  if (!b || player.busy) return;
  S.after = !!b.dataset.after;
  S.direct ? direct() : show(S.cue);
};
$('si-switch').onclick = flip;
$('si-direct').onclick = direct;
$('si-reset').onclick = () => begin();
$('si-tabs').onclick = e => { const b = e.target.closest('button'); if (b) side(b.dataset.side); };
$('si-prev').onclick = () => { S.trial--; trial(); };
$('si-following').onclick = () => { S.trial++; trial(); };
$('si-disagree').onclick = () => {
  const list = S.practice.trials;
  for (let i = 1; i <= list.length; i++) { const k = (S.trial + i) % list.length; if (disagree(list[k])) { S.trial = k; break; } }
  trial();
};
$('si-start').onchange = async e => { await begin(e.target.value); $('signs').scrollIntoView({ block: 'start' }); };

// Leaving stops the animation and cancels unfinished practice. Coming back keeps what was on the page.
export const lesson = {
  enter() { if (!S.start) begin(); },
  leave() { if (player.busy) player.finish(); cancel(); controls(); },
};
