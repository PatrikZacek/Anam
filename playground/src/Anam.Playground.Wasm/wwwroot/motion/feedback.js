// Motion Lab, lesson 3. Two robots, the same reports. C# runs the planners, scores the hands and names what each
// planner did. This module delivers the visitor's report and explains. It never decides what a planner changes.
import { startMotionEngine } from '../engine.js?v=dev';
import { ICON, MOVES, Player, SIGNS, bits, label, stage, tick } from './stage.js?v=dev';
import { change, follows } from './words.js?v=dev';

const $ = id => document.getElementById(id);
const DATA = { '01': 'data/feedback-01.json?v=dev', '02': 'data/feedback-02.json?v=dev' };
const NAMES = ['Quick robot: try a change immediately', 'Careful robot: wait for more evidence'], SHORT = ['The quick robot', 'The careful robot'];

// Demo: `trial` is the one on stage and `told` says whether its report has been passed on yet.
const S = { api: null, start: null, mode: 'demo', trial: 0, seen: -1, told: false, moved: false, round: null, last: null, log: [], load: 0 };
const views = [stage($('fb-quick'), 'Robot that changes at once'), stage($('fb-careful'), 'Robot that waits for more evidence')];
const player = new Player($('fb-player'), { settled: () => { S.moved = true; results(); }, changed: () => controls() });

function fail(message) {
  $('fb-failed-text').textContent = message;
  $('fb-failed').hidden = !message;
}
function check(res) {
  if (res.ok) return res;
  fail(res.message);
  throw new Error(res.message);
}

// ── On stage ─────────────────────────────────────────────────────────────────────────────────────────────

const shown = () => S.mode === 'demo' ? S.start.trials[S.trial].robots.map(r => r.attempt) : S.round.robots;
const needed = a => S.mode === 'own' && S.round.switched ? 1 - a.cue : a.cue;
const said = ok => `<b class="${ok ? 'yes' : 'no'}">${ok ? 'It worked' : 'It missed'}</b>`;
const byte = b => `<code>${b}</code> (${MOVES[parseInt(b, 16) & 1]})`;

function reaction(r) {
  const left = r.planner.allowance?.[r.cue], sign = SIGNS[r.cue];
  return {
    try: () => `Starts a test for ${sign}: ${byte(r.from)} becomes ${byte(r.to)}.`,
    restore: () => `Ends the test. ${byte(r.from)} goes back to ${byte(r.to)}.`,
    accept: () => `The new byte ${byte(r.to)} has won. It stays.`,
    count: () => `Still testing ${byte(r.to)}. Good reports lead by ${r.planner.lead}. It needs 3.`,
    wait: () => `It is testing a byte for ${sign}, so this report doesn’t count.`,
    tolerate: () => `Lets it go and keeps ${byte(r.to)}. ${left ? `It can let ${left} more go.` : 'The next one starts a test.'}`,
    keep: () => left == null ? `Keeps ${byte(r.to)}.` : `Keeps ${byte(r.to)}. It can let ${left} bad reports go.`,
  }[r.event]();
}
function planner(a, after) {
  const p = a.planner, left = (after ?? p).allowance?.[a.cue];
  return `<span class="mo-source memory">Planner says <code>${a.plannerByte}</code> ${bits(a.plannerByte)} → <b>${MOVES[a.plan]}</b></span>` +
    (p.testing === a.cue ? `<span class="mo-source">on trial, was <code>${p.old}</code></span>` : '') +
    (left == null ? '' : `<span class="mo-source fb-left" aria-label="Can let ${left} bad reports go for ${SIGNS[a.cue]}">can ignore <span aria-hidden="true">${'●'.repeat(left)}${'○'.repeat(3 - left)}</span></span>`);
}
// The landing comes first. The report arrives after it and cannot change it.
function results() {
  const attempts = shown(), trial = S.mode === 'demo' ? S.start.trials[S.trial] : null;
  views.forEach((v, i) => {
    const a = attempts[i], lines = [];
    if (S.moved) lines.push(tick(a.hit, a.hit ? 'Both hands landed' : a.plan !== needed(a) ? `Missed. ${SIGNS[a.cue]} needs ${MOVES[needed(a)]}` : 'A hand missed'));
    if (S.moved && trial && S.told) {
      const r = trial.robots[i];
      v.sources.innerHTML = planner(a, r.reaction.planner);
      lines.push(`<li class="fb-told">The planner hears: ${said(r.heard.planner)}</li>`, `<li class="fb-did">${reaction(r.reaction)}</li>`);
    }
    if (!trial && follows(S.log.at(-1)?.round, S.round)) lines.push(`<li class="fb-told">Your last report: ${said(S.last.said)}</li>`, `<li class="fb-did">${reaction(S.last.reactions[i])}</li>`);
    v.result.innerHTML = `<ul class="si-ticks">${lines.join('')}</ul>`;
  });
}
function put() {
  const plans = S.start.plans;
  S.moved = false;
  shown().forEach((a, i) => {
    const v = views[i];
    v.title.textContent = NAMES[i];
    v.label.innerHTML = S.mode === 'demo'
      ? label('Recorded run', `ANAM-039b · start ${S.start.id} · trial ${S.start.trials[S.trial].number}`)
      : label('Your test', `Attempt ${S.round.number}${S.round.switched ? ' · rule switched' : ''}`);
    v.bot.aim(plans[needed(a)].map(h => h.planned));
    v.sources.innerHTML = planner(a);
  });
  player.show(shown().map((a, i) => [views[i], a]));
  results();
  path();
}
function side(name) {
  $('fb-stages').dataset.side = name;
  for (const b of $('fb-tabs').children) b.setAttribute('aria-pressed', String(b.dataset.side === name));
}

// ── Recorded trials ──────────────────────────────────────────────────────────────────────────────────────

function watch(k) {
  S.mode = 'demo';
  S.trial = k;
  S.told = k <= S.seen || k > 0;
  S.seen = Math.max(S.seen, k);
  put();
  player.play();
}
function main() {
  if (S.mode === 'own' || player.busy) return;
  if (S.seen < 0) return watch(0);
  if (!S.told) { S.told = true; results(); return controls(); }
  if (S.trial < 2) return watch(S.trial + 1);
  own();
}

function heard() {
  const t = S.start.trials[S.trial];
  $('heard').hidden = S.mode !== 'demo' || !S.told || !S.moved;
  if ($('heard').hidden) return;
  const row = (r, i, who, happened, ok) => `<tr>${who === 'Planner' ? `<th scope="rowgroup" rowspan="3">${SHORT[i]}</th>` : ''}<th scope="row">${who}</th><td>${happened}</td><td>${said(ok)}</td></tr>`;
  const arm = (r, side, name) => [name, `The hand ${r.attempt[side].followedPlan ? 'followed' : 'missed'} the plan <code>${r.attempt.command.slice(side === 'left' ? 0 : 4, side === 'left' ? 4 : 8).match(/../g).join(' ')}</code>`, r.heard[side]];
  $('fb-heard-note').textContent = `Trial ${t.number}. The planner hears about the task. Each arm hears about its own hand. Any of the three reports can be wrong.`;
  $('fb-heard').innerHTML = `<table class="mo-table"><thead><tr><th></th><th scope="col">Who</th><th scope="col">What happened</th><th scope="col">What it heard</th></tr></thead>${
    t.robots.map((r, i) => `<tbody>${row(r, i, 'Planner', r.attempt.hit ? 'The task worked' : 'The task was missed', r.heard.planner)}${row(r, i, ...arm(r, 'left', 'Left arm'))}${row(r, i, ...arm(r, 'right', 'Right arm'))}</tbody>`).join('')}</table>`;
}

// ── The visitor's own verdicts ───────────────────────────────────────────────────────────────────────────

function own() {
  S.mode = 'own';
  S.round = check(S.api.feedbackStart()).round;
  S.last = null;
  S.log = [];
  $('heard').hidden = true;
  log();
  put();
  player.play();
}
function report(good) {
  if (S.mode !== 'own' || player.busy || !S.moved) return;
  const was = S.round;
  S.last = check(S.api.feedbackReport(good)).answer;
  S.log.push({ round: was, answer: S.last });
  log();
  next(was.cue, was.switched);
}
function next(cue, switched) {
  S.round = check(S.api.feedbackNext(cue, switched)).round;
  put();
  player.play();
}
function log() {
  $('verdicts').hidden = S.mode !== 'own';
  const cell = (e, i) => { const a = e.round.robots[i]; return `<td>${byte(a.plannerByte)} <b class="${a.hit ? 'yes' : 'no'}">${a.hit ? 'hit' : 'miss'}</b><br><span class="small">${reaction(e.answer.reactions[i])}</span></td>`; };
  const truth = t => t[0] && t[1] ? 'true' : !t[0] && !t[1] ? 'false' : `true only for ${t[0] ? 'the quick robot' : 'the careful robot'}`;
  $('fb-log').innerHTML = S.log.length ? `<table class="mo-table fb-table"><thead><tr><th scope="col">Attempt</th><th scope="col">You reported</th><th scope="col">${NAMES[0]}</th><th scope="col">${NAMES[1]}</th></tr></thead><tbody>${
    S.log.map(e => `<tr><th scope="row">${e.round.number}<br><span class="small muted">${SIGNS[e.round.cue]}, needs ${MOVES[e.round.switched ? 1 - e.round.cue : e.round.cue]}</span></th><td>${said(e.answer.said)}<br><span class="small muted">${truth(e.answer.true)}</span></td>${cell(e, 0)}${cell(e, 1)}</tr>`).reverse().join('')}</tbody></table>`
    : '<p class="muted">Nothing reported yet.</p>';
}

// ── Words and buttons ────────────────────────────────────────────────────────────────────────────────────

function both(list) {
  const [a, b] = list.map(x => x.hit);
  return a && b ? 'Both robots hit.' : !a && !b ? 'Both robots missed.' : a ? 'The quick robot hit, the careful one missed.' : 'The quick robot missed, the careful one hit.';
}
function say() {
  if (S.mode === 'own') {
    if (player.busy) return S.last && follows(S.log.at(-1).round, S.round) ? 'Both planners heard you. Here is what they do next.' : S.last ? `Both robots see ${SIGNS[S.round.cue]}. It asks for ${MOVES[needed(S.round)]} now.` : 'Two robots with the same planner bytes. Same sign, same try.';
    if (!S.moved) return 'Play to the end, then give your report.';
    if (!S.last && S.round.robots.every(a => a.hit)) return 'Both hands landed, on both robots. Now report a miss and see who believes you.';
    const what = change(S.log.at(-1)?.round, S.round, MOVES);
    return `${both(S.round.robots)} ${what || 'Report whatever you like. Both planners hear the same.'}`;
  }
  const t = S.start.trials[S.trial], [a, b] = t.robots;
  if (player.busy) return `Trial ${t.number}. Both robots see ${SIGNS[t.cue]}.`;
  if (S.seen < 0) return `Both robots have practiced ${t.number - 1} times. ${SIGNS[t.cue]} asks for ${MOVES[t.cue]}. Watch the next try.`;
  if (!S.told) return 'You saw both hands land, on both robots. But both planners are about to hear “It missed.” What will each one do?';
  const what = both([a.attempt, b.attempt]);
  if (S.trial === 0) return 'The landing was real, the report was wrong. The quick robot gives up a byte that worked. The careful one lets it go.';
  if (S.trial === 1) return what + (a.reaction.event === 'restore' ? ' One bad report ends the quick robot’s test, and its old byte comes back.' : ' The next trial shows what that does.');
  return `${what} Now you judge them. Both will start with the same bytes.`;
}
function controls() {
  if (!S.start) return;
  const busy = player.busy, m = $('fb-main'), mine = S.mode === 'own', n = S.start.trials.map(t => t.number);
  m.hidden = mine;
  m.disabled = false;
  m.setAttribute('aria-disabled', String(busy));
  m.textContent = S.seen < 0 ? `Watch trial ${n[0]}` : !S.told ? 'Pass on the report' : S.trial < 2 ? `Watch trial ${n[S.trial + 1]}` : 'Judge them yourself';
  $('fb-verdict').hidden = $('fb-more').hidden = !mine;
  for (const id of ['fb-hit', 'fb-miss']) $(id).setAttribute('aria-disabled', String(busy || !S.moved));
  for (const b of $('fb-more').children) b.setAttribute('aria-disabled', String(busy));
  if (mine) {
    $('fb-sign').textContent = `Show ${SIGNS[1 - S.round.cue]} instead`;
    $('fb-rule').textContent = S.round.switched ? 'Switch the rule back' : 'Switch the rule';
  }
  for (const b of $('fb-path').children) b.setAttribute('aria-disabled', String(busy));
  if (S.mode === 'demo') heard();
  $('fb-say').textContent = say();
}
// The sign on show, what it asks for, and a way back to the trials already seen.
function path() {
  const a = shown()[0], mine = S.mode === 'own';
  const step = (text, on, open, go) => {
    const b = Object.assign(document.createElement('button'), { type: 'button', textContent: text, disabled: !open });
    b.setAttribute('aria-pressed', String(on));
    b.onclick = () => { if (!player.busy) go(); };
    return b;
  };
  const sign = document.createElement('span');
  sign.className = 'fb-sign';
  sign.innerHTML = `<span class="si-icon">${ICON[a.cue]}</span><span class="si-name">${SIGNS[a.cue]}<small>asks for <b>${MOVES[needed(a)]}</b></small></span>`;
  $('fb-path').replaceChildren(sign,
    ...S.start.trials.map((t, k) => step(`Trial ${t.number}`, !mine && k === S.trial, k <= S.seen, () => { $('verdicts').hidden = true; watch(k); })),
    step('Your own verdict', mine, S.seen >= 2, own));
}

// ── Loading ──────────────────────────────────────────────────────────────────────────────────────────────

async function open(id) {
  const load = ++S.load;
  player.stop();
  S.start = null;
  $('feedback-lab').setAttribute('aria-busy', 'true');
  $('fb-main').disabled = true;
  for (const c of ['fb-verdict', 'fb-more', 'heard', 'verdicts']) $(c).hidden = true;
  const answer = await fetch(new URL(DATA[id], import.meta.url));
  if (!answer.ok) throw new Error('The recorded example could not be downloaded.');
  const file = await answer.text();
  if (load !== S.load) return;
  const res = S.api.feedbackOpen(id, file);
  if (!res.ok) throw new Error(res.message);
  Object.assign(S, { start: res.start, mode: 'demo', trial: 0, seen: -1, told: false, round: null, last: null, log: [] });
  put();
  for (const v of views) v.sources.textContent = '';
  controls();
  $('feedback-lab').removeAttribute('aria-busy');
  $('fb-start').value = id;
}
async function begin(id = $('fb-start').value) {
  fail('');
  const status = $('fb-status');
  try {
    S.api ??= await startMotionEngine();
    await open(id);
    status.textContent = 'Running in your browser';
    status.className = 'runtime live';
  } catch (e) {
    console.error(e);
    status.textContent = 'Not running';
    status.className = 'runtime failed';
    $('fb-say').textContent = 'The robots are not available right now.';
    fail(/recorded|download/i.test(e.message) ? e.message : 'The machine could not start. Check your connection and try again.');
  }
}

side('with');
const free = run => () => { if (S.start && !player.busy) run(); };
$('fb-retry').onclick = () => S.api ? begin() : location.reload();
$('fb-main').onclick = free(main);
$('fb-hit').onclick = free(() => report(true));
$('fb-miss').onclick = free(() => report(false));
$('fb-sign').onclick = free(() => next(1 - S.round.cue, S.round.switched));
$('fb-rule').onclick = free(() => next(S.round.cue, !S.round.switched));
$('fb-reset').onclick = free(own);
$('fb-tabs').onclick = e => { const b = e.target.closest('button'); if (b) side(b.dataset.side); };
$('fb-start').onchange = async e => { await begin(e.target.value); $('feedback').scrollIntoView({ block: 'start' }); };

export const lesson = {
  enter() { if (!S.start) begin(); },
  leave() { if (player.busy) player.finish(); },
};
