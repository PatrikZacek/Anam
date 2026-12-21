// Pip's Cookie Orders. Presentation only: every box, candidate and commit comes from CookieExports (C#, in the VM).
import { startCookieEngine } from '../engine.js?v=dev';

const $ = id => document.getElementById(id);
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const wait = ms => new Promise(r => setTimeout(r, reduced ? 0 : ms));
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const STORE = 'anam.cookies.book.v1';

const BADGE = {
  moon: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M15.5 3.5a8.5 8.5 0 1 0 5 15.3A7 7 0 0 1 15.5 3.5z" fill="currentColor"/></svg>',
  leaf: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20 4C10 4 4 9 4 16c0 1.3.3 2.6.8 3.7C7 13 11 10 16 8c-4 3-7.5 6.5-9.6 12.2.9.5 2 .8 3.1.8C16 21 20 14 20 4z" fill="currentColor"/></svg>',
};
const BADGE_NAME = { moon: 'Moon', leaf: 'Leaf' };
const OP_LINE = { blank: 'Leave the tray as it is', add: 'Add the number on the card', subtract: 'Take away the number on the card' };
const VERB = { add: 'Add', take: 'Take away' };

const S = { engine: null, view: null, verb: 'add', quantity: 3, tray: 8, busy: false, listing: null, guess: null, inspecting: null };

// ---- Pip ------------------------------------------------------------------------------------------------------

function drawPip() {
  $('ck-pip').innerHTML = `
  <svg class="pip" viewBox="0 0 160 170" role="img" aria-label="Pip, a small baker robot">
    <ellipse cx="80" cy="162" rx="46" ry="5" fill="rgba(28,34,48,.15)"/>
    <rect x="56" y="134" width="14" height="24" rx="6" fill="var(--dog-joint)"/><rect x="90" y="134" width="14" height="24" rx="6" fill="var(--dog-joint)"/>
    <rect x="38" y="78" width="84" height="62" rx="22" fill="var(--dog-body)"/>
    <rect x="52" y="94" width="56" height="34" rx="10" fill="#f8f1e2"/>
    <text class="pip-count" id="pip-count" x="80" y="117" text-anchor="middle">·</text>
    <g class="pip-arm left"><rect x="20" y="88" width="22" height="12" rx="6" fill="var(--dog-joint)"/></g>
    <g class="pip-arm right"><rect x="118" y="88" width="22" height="12" rx="6" fill="var(--dog-joint)"/></g>
    <rect x="70" y="68" width="20" height="14" rx="5" fill="var(--dog-joint)"/>
    <g class="pip-head">
      <rect x="42" y="30" width="76" height="44" rx="16" fill="var(--dog-body)"/>
      <rect class="visor" x="52" y="40" width="56" height="22" rx="10" fill="var(--dog-visor)"/>
      <circle class="eye" cx="68" cy="51" r="4.5" fill="var(--eye)"/><circle class="eye" cx="92" cy="51" r="4.5" fill="var(--eye)"/>
      <path d="M50 30c-8-2-12-10-6-16 4-5 11-4 14 0 2-7 12-9 18-4 5-6 16-5 19 3 6-3 14 1 13 9-1 6-6 8-10 8z" fill="#fffdf8" stroke="var(--card-edge)" stroke-width="2"/>
    </g>
  </svg>`;
}

function pipWorking(on) { $('ck-pip').classList.toggle('working', on); }

// ---- Scene ----------------------------------------------------------------------------------------------------

function cookies(n, cls = '') {
  return Array.from({ length: n }, (_, i) => `<i class="ck-cookie ${cls}" style="--i:${i}"></i>`).join('');
}

function drawTicket(verb, quantity, tray) {
  const badge = S.view?.badges.find(b => b.verb === verb);
  $('ck-ticket').innerHTML = badge ? `<span class="ck-badge ${badge.badge}">${BADGE[badge.badge]}</span><b>${VERB[verb]} ${quantity}</b>` : '';
}

function showTray(tray) {
  $('ck-tray-view').innerHTML = cookies(tray);
  $('ck-tray-count').textContent = `${tray} cookie${tray === 1 ? '' : 's'}`;
}

async function showBox(output, from) {
  const box = $('ck-box-view');
  box.innerHTML = '';
  $('ck-box-count').textContent = '…';
  pipWorking(true);
  await wait(350);
  // Pip moves the tray into the box, then the arithmetic adds cookies from the jar or puts some back.
  box.innerHTML = cookies(Math.min(from, output), 'in') + cookies(Math.max(0, output - from), 'new');
  if (output < from) box.insertAdjacentHTML('beforeend', cookies(from - output, 'out'));
  await wait(700);
  box.querySelectorAll('.out').forEach(c => c.remove());
  pipWorking(false);
  $('ck-box-count').textContent = output === 0 ? 'empty (0)' : `${output} cookie${output === 1 ? '' : 's'}`;
  const count = document.getElementById('pip-count');
  if (count) count.textContent = String(output);
}

// ---- Book -----------------------------------------------------------------------------------------------------

function pageHtml(p, editing) {
  const badge = S.view.badges.find(b => b.verb === p.verb);
  const ran = p.lastRun;
  const learned = p.op !== 'blank';
  const changed = S.view.changedFromFactory;
  const bytes = [0, 1, 2].map(k => {
    const byte = p.bytes.slice(2 * k, 2 * k + 2);
    return `<span class="${changed.includes(p.slot + k) ? 'new' : ''}">${byte}</span>`;
  }).join(' ');
  const margin = editing ?? p.margin;
  return `
  <article class="ck-page ${p.opened ? 'opened' : ''} ${editing ? 'editing' : ''}" data-verb="${p.verb}" aria-label="${BADGE_NAME[p.badge]} page">
    <header><span class="ck-badge ${p.badge}">${BADGE[p.badge]}</span><b>${BADGE_NAME[p.badge]}</b>
      <span class="ck-meta">token ${p.token} · bytes ${p.slot}–${p.slot + 2}</span></header>
    <p class="ck-cardnum">${ran ? `Card number: <b>${ran.quantity}</b> · tray ${ran.tray}` : 'No order received yet'}</p>
    <ol class="ck-lines">
      <li class="fixed">Take the tray</li>
      <li class="slot ${learned ? 'learned' : 'blank'}">
        ${p.history.map(h => `<s class="ck-old">${esc(h.line)}</s>`).join('')}
        <span class="ck-rule">${esc(p.line)}</span>
        <code class="ck-bytes" title="Program bytes ${p.slot}–${p.slot + 2}">${bytes}</code>
        ${margin ? `<span class="ck-pencil ${margin.note ? 'kept' : ''}">✎ ${esc(margin.line)}${margin.note ? ` · ${esc(margin.note)}` : ''}</span>` : ''}
      </li>
      <li class="fixed">Pack the result</li>
    </ol>
    <p class="ck-example">${ran ? esc(ran.example) : ''}</p>
    <p class="ck-state ${p.confirmed ? 'ok' : ''}">${p.confirmed ? 'Approved by you' : learned ? 'Not approved yet' : 'Nothing learned yet'}</p>
    <button class="text-btn" type="button" data-inspect="${p.verb}" ${S.view.edits.some(e => e.token === p.token) || ran ? '' : 'disabled'}>Inspect this page</button>
  </article>`;
}

function drawBook(editing = null) {
  const v = S.view;
  $('ck-pages').innerHTML = v.pages.map(p => pageHtml(p, editing?.verb === p.verb ? editing : null)).join('');
  $('ck-revision').textContent = `Program revision ${v.revision} · ${v.changedFromFactory.length} byte${v.changedFromFactory.length === 1 ? '' : 's'} differ from the factory program`;
  if ($('ck-program').open) drawListing();
}

function drawListing() {
  const r = S.engine.listing(S.view.program);
  if (!r.ok) { $('ck-listing').innerHTML = `<li class="bad">${esc(r.message)}</li>`; return; }
  const changed = S.view.changedFromFactory;
  const slot = pc => (pc >= 49 && pc <= 51) || (pc >= 55 && pc <= 57);
  $('ck-listing').innerHTML = r.lines.map(l => {
    const isNew = [...Array(l.length).keys()].some(k => changed.includes(l.pc + k));
    return `<li class="${slot(l.pc) ? 'slot' : ''} ${isNew ? 'new' : ''}"><span class="pc">@${l.pc}</span><code>${l.bytes.match(/../g).join(' ')}</code><span class="txt">${esc(l.text)}</span><span class="plain">${esc(l.plain)}</span></li>`;
  }).join('');
}

// ---- Teaching controls ----------------------------------------------------------------------------------------

const GUIDE = {
  start: 'Hand Pip Add 3 with 8 cookies on the tray and see what he packs.',
  verdict: 'Was the box right? Tell Pip.',
  'teach-take': 'The moon page is learned. Now try Take away 3 with 8 cookies, and keep an eye on the moon page.',
  'teach-add': 'The leaf page is learned. Now try Add 3 with 8 cookies, and keep an eye on the leaf page.',
  teach: 'Pick an order, a number and a tray.',
  ready: 'Both pages are learned and approved. Time to stop teaching.',
  exhausted: 'That page already said Take away, and you said Wrong again. Pip has no candidate left for it. Open a saved book, or start a new lesson below.',
  declined: 'The machine declined Pip\'s edit, so the page stays as it was.',
  service: 'Pip is running the counter.',
  'service-done': 'The shift is over.',
  fault: 'Pip\'s machine stopped with a fault.',
};

function drawControls() {
  const v = S.view;
  const pending = v.order?.pending;
  $('ck-teach').hidden = !!pending || v.mode !== 'teach';
  $('ck-verdict').hidden = !pending;
  for (const b of document.querySelectorAll('.ck-order')) {
    const badge = v.badges.find(x => x.verb === b.dataset.verb);
    b.innerHTML = `<span class="ck-badge ${badge.badge}">${BADGE[badge.badge]}</span><span><b>${VERB[b.dataset.verb]} <span class="q">${S.quantity}</span></b><small>${BADGE_NAME[badge.badge]} badge</small></span>`;
    b.setAttribute('aria-pressed', String(b.dataset.verb === S.verb));
  }
  $('ck-quantity').textContent = S.quantity;
  $('ck-tray').textContent = S.tray;
  for (const step of document.querySelectorAll('.ck-step')) {
    const value = S[step.dataset.field];
    step.querySelector('.ck-dec').disabled = value <= +step.dataset.min;
    step.querySelector('.ck-inc').disabled = value >= +step.dataset.max;
  }
  $('ck-give').disabled = S.busy || v.mode !== 'teach' || !S.ready;
  if (pending) {
    const o = v.order;
    const last = o.attempts.at(-1);
    $('ck-expect').innerHTML = `${last.retry ? `<span class="ck-retry">Retry ${last.n - 1}</span> ` : ''}Pip packed <b>${last.output}</b>. The customer wanted <b>${o.expected}</b>.`;
  }
  for (const id of ['ck-right', 'ck-wrong', 'ck-aside']) $(id).disabled = S.busy;
  const guide = v.fault ? `${GUIDE.fault} ${v.fault}` : GUIDE[v.guide] ?? '';
  $('ck-guide').textContent = guide;
  // The counter is always open to a ready session with nothing waiting: a partly trained Pip can be tested too.
  const ready = v.guide === 'ready';
  $('ck-ready').hidden = v.mode !== 'teach' || !!pending || !S.ready || v.counters.orders === 0;
  $('ck-serve-open').textContent = ready ? 'Run the counter' : 'Test the book as it is';
  $('ck-serve-open').className = ready ? 'primary big' : '';
  $('ck-ready-note').textContent = ready ? 'No more lessons. Six customers, no hints, no retries.' : 'Pip has not learned and approved both pages yet. You can still run the shift: misses stay misses, and teaching resumes afterwards.';
  $('ck-serve-open').disabled = S.busy;
}

function preview() {
  if (S.busy || S.view?.order?.pending) return;
  drawTicket(S.verb, S.quantity, S.tray);
  showTray(S.tray);
}

function say(text) { $('ck-say').textContent = text; }

// ---- Actions --------------------------------------------------------------------------------------------------

function apply(r) {
  if (!r.ok) {
    say(r.message);
    return false;
  }
  S.view = r.view;
  return true;
}

async function guarded(fn) {
  if (S.busy) return;
  S.busy = true;
  drawControls();
  try { await fn(); }
  catch (e) { say(`Something went wrong on the page: ${e.message}`); }
  finally { S.busy = false; render(); }
}

const give = () => guarded(async () => {
  const r = S.engine.give(S.verb, S.quantity, S.tray);
  if (!apply(r)) return;
  const o = S.view.order;
  drawTicket(o.verb, o.quantity, o.tray);
  showTray(o.tray);
  drawBook();
  const a = o.attempts.at(-1);
  await showBox(a.output, o.tray);
  const page = S.view.pages.find(p => p.verb === o.verb);
  say(`${VERB[o.verb]} ${o.quantity} with ${o.tray} on the tray. Pip opened the ${BADGE_NAME[page.badge].toLowerCase()} page: “${page.line}”. He packed ${a.output}.`);
});

const verdict = right => guarded(async () => {
  const o = S.view.order;
  const before = S.view;
  const r = S.engine.verdict(o.id, o.attempts.length, right);
  if (!r.ok) { say(r.message); return; }
  const edit = r.view.edits.at(-1);
  const verb = o.verb;
  if (edit.outcome === 'replaced' || edit.outcome === 'identical' || edit.outcome === 'declined') {
    // Before the commit: show the candidate in the margin of the page Pip opened, on the old book.
    drawBook({ verb, line: OP_LINE[edit.proposedOp], note: null });
    say(`Wrong. Pip looked at the ${BADGE_NAME[o.badge].toLowerCase()} page and pencilled a candidate: “${OP_LINE[edit.proposedOp]}”.`);
    await wait(1100);
  }
  S.view = r.view;
  drawBook();
  const now = S.view.order;
  if (edit.outcome === 'approved') say('Right. Pip keeps his book as it is. Approval writes nothing.');
  else if (edit.outcome === 'replaced') {
    say(`The machine accepted the edit: “${OP_LINE[edit.newOp]}” is now on the page. Pip tries the same order again.`);
    const a = now.attempts.at(-1);
    await wait(500);
    await showBox(a.output, now.tray);
    say(`Retry: Pip packed ${a.output}${a.correct ? '.' : ', which is still not what the customer wanted.'}`);
  } else if (edit.outcome === 'identical') say('The machine accepted the edit, but it changed no byte.');
  else if (edit.outcome === 'declined') say('The machine declined the edit. The candidate stays in the margin: couldn\'t save.');
  else if (edit.outcome === 'exhausted') say('Wrong again. The page already says Take away, and Pip has nothing left to try.');
  void before;
});

const setAside = () => guarded(async () => {
  if (apply(S.engine.setAside())) say('Order set aside. Nothing reached Pip.');
});

// ---- Run the counter ------------------------------------------------------------------------------------------

function drawService() {
  const s = S.view.service;
  $('counter').hidden = !s;
  if (!s) return;
  const third = s.queue[2];
  $('ck-predict-q').textContent = `Customer 3 wants ${VERB[third.verb]} ${third.quantity} with ${third.tray} on the tray. What will Pip pack?`;
  $('ck-predict').hidden = S.guess !== null || s.next > 2 || s.next < 0;
  $('ck-queue').innerHTML = s.queue.map(c => `
    <li class="${c.output === null ? '' : c.correct ? 'right' : 'wrong'} ${s.next === c.n - 1 ? 'next' : ''}">
      <span class="ck-badge ${c.badge}">${BADGE[c.badge]}</span>
      <span class="ck-q-order">${VERB[c.verb]} ${c.quantity} · tray of ${c.tray}</span>
      <span class="ck-q-box">${c.output === null ? '—' : `${c.output} ${c.correct ? '✓' : `✗ wanted ${c.expected}`}`}</span>
      ${c.n === 3 && S.guess !== null && S.guess !== 'skip' ? `<span class="ck-q-guess">you guessed ${S.guess}</span>` : ''}
    </li>`).join('');
  $('ck-score').innerHTML = `
    <div><dt>Orders correct on the first try</dt><dd>${s.firstTry}/${s.queue.filter(c => c.output !== null).length}</dd></div>
    <div><dt>Corrections during service</dt><dd>${s.corrections}</dd></div>
    <div><dt>Program edits during service</dt><dd>${s.edits}</dd></div>`;
  $('ck-serve-next').disabled = $('ck-serve-rest').disabled = S.busy || s.done || (s.next === 2 && S.guess === null);
  $('ck-serve-close').disabled = S.busy;
  $('ck-end').hidden = !s.done;
  if (s.done) {
    $('ck-end').innerHTML = s.firstTry === s.queue.length
      ? `<p><b>Six of six on the first try</b>, with no corrections and no edits. Pip's program is byte for byte what it was when the counter opened. The number on the card changed from customer to customer and his program did not: each page reads the number afresh every time. He also switched between his two pages with no lesson in between.</p>`
      : `<p><b>${s.firstTry} of ${s.queue.length} on the first try.</b> Pip's program is unchanged; the misses stay misses. Open his book to see which page is still blank or wrong, then go back to teaching.</p>`;
  }
}

const serveOne = async () => {
  const r = S.engine.serveNext();
  if (!apply(r)) return false;
  const s = S.view.service;
  const c = s.queue[s.next < 0 ? s.queue.length - 1 : s.next - 1];
  drawTicket(c.verb, c.quantity, c.tray);
  showTray(c.tray);
  drawService();
  drawBook();
  await showBox(c.output, c.tray);
  say(`Customer ${c.n}: ${VERB[c.verb]} ${c.quantity} with ${c.tray}. Pip packed ${c.output}${c.correct ? '.' : `; the customer wanted ${c.expected}.`}`);
  return true;
};

// ---- Inspector ------------------------------------------------------------------------------------------------

const OUTCOME = {
  approved: ['Approved', 'Right: Pip stopped without touching his program. An approval is not an edit.'],
  replaced: ['Replaced', 'A successful replacement. The machine checked the copy with its verifier and installed it whole. It takes effect from the next message.'],
  identical: ['Identical write', 'The machine accepted the copy, but it matched the program byte for byte. Nothing changed.'],
  declined: ['Declined', 'The machine refused to install the copy. The candidate stays in the margin; the active program is unchanged.'],
  exhausted: ['No candidate left', 'The page already held Take away, the last candidate. Pip stopped without starting a copy.'],
};

function bytes(hex) { return hex.match(/../g).join(' '); }

function stepsHtml(rec, title) {
  if (!rec.verified) return `<p class="notice">The instruction path is not shown: ${esc(rec.mismatch ?? 'it could not be checked against the records')}.</p>`;
  return `<details class="ck-path"><summary>${title} (${rec.instructions} instructions, reconstructed)</summary>
    <p class="small muted">Reconstructed: this machine records activations and edits, not single instructions. The path re-runs the recorded program over the recorded memory and reproduces the instruction count, the memory afterwards and every BEGIN, PATCH and COMMIT record.</p>
    <ol class="ck-steps">${rec.steps.map(s => `<li><span class="pc">@${s.pc}</span><code>${esc(s.text)}</code><span class="plain">${esc(s.plain)}</span><span class="did">${esc(s.did)}</span></li>`).join('')}</ol></details>`;
}

function inspect(verb) {
  const v = S.view;
  const page = v.pages.find(p => p.verb === verb);
  const edits = v.edits.filter(e => e.token === page.token && e.outcome !== 'approved');
  const latest = edits.at(-1);
  const order = v.order?.verb === verb ? v.order : null;
  const attempt = order?.attempts.at(-1);
  let html = `<h3>${BADGE_NAME[page.badge]} page · bytes ${page.slot}–${page.slot + 2} · now <code>${bytes(page.bytes)}</code></h3>`;
  if (latest) {
    const [name, text] = OUTCOME[latest.outcome];
    const a = S.engine.inspect(latest.activationId);
    html += `<div class="ck-edit ${latest.outcome}">
      <p><span class="ck-tag">${name}</span> ${text}</p>
      <dl class="ck-facts">
        <div><dt>Old bytes</dt><dd><code>${bytes(latest.oldBytes)}</code> ${esc(OP_LINE[latest.oldOp])}</dd></div>
        <div><dt>Proposed</dt><dd><code>${bytes(latest.proposedBytes)}</code> ${latest.proposedOp ? esc(OP_LINE[latest.proposedOp]) : '—'}</dd></div>
        <div><dt>Committed</dt><dd><code>${bytes(latest.committedBytes)}</code> ${esc(OP_LINE[latest.newOp])}</dd></div>
        <div><dt>Actor</dt><dd>neuron ${latest.actor} (Pip himself)</dd></div>
        <div><dt>Records</dt><dd>${latest.beginPc != null ? `BEGIN @${latest.beginPc} · ${latest.patches.map(p => `PATCH @${p.pc} byte ${p.address}: ${p.before.toString(16).padStart(2, '0').toUpperCase()}→${p.after.toString(16).padStart(2, '0').toUpperCase()}${p.before === p.after ? ' (same value)' : ''}`).join(' · ')} · COMMIT @${latest.commitPc} ${latest.commitAccepted ? 'accepted' : 'declined'}` : 'no edit records'}</dd></div>
        <div><dt>Tick</dt><dd>${latest.tick}</dd></div>
        <div><dt>Changed addresses</dt><dd>${latest.changedAddresses.length ? latest.changedAddresses.join(', ') : 'none'}</dd></div>
      </dl>
      ${a.ok ? stepsHtml(a.activation.reconstruction, 'How Pip chose the candidate') : ''}
    </div>`;
    if (edits.length > 1) html += `<p class="small muted">Earlier on this page: ${edits.slice(0, -1).map(e => `${OUTCOME[e.outcome][0].toLowerCase()} (${esc(OP_LINE[e.oldOp])} → ${esc(OP_LINE[e.newOp])})`).join('; ')}.</p>`;
  } else html += '<p class="muted">Pip has not edited this page.</p>';
  const ran = page.lastRun;
  if (ran) {
    const id = ran.activationId;   // the activation that packed the box shown on this page
    if (id) {
      const a = S.engine.inspect(id);
      if (a.ok) html += `<h4>The last tray on this page</h4><p>Tray ${ran.tray}, card number ${ran.quantity}: the box came out ${ran.output}. ${esc(ran.example)}. Changing the number on the card changes no byte of the program; the line reads it from memory each time.</p>${stepsHtml(a.activation.reconstruction, 'Which lines ran')}`;
    }
  }
  $('ck-inspect-body').innerHTML = html;
  $('ck-inspect').hidden = false;
  S.inspecting = verb;
  $('ck-inspect').focus();
  $('ck-inspect').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
}

// ---- Lab ------------------------------------------------------------------------------------------------------

const EXPERIMENTS = [
  { name: 'erase', title: 'Erase memory', q: 'Clear all 256 bytes of Pip\'s memory, including his last box. Keep his program. Will Add 3 on 11 still give 14?', choices: ['Yes, 14', 'No, he forgot'] },
  { name: 'restore', title: 'Restore original code', q: 'Put back Pip\'s original program but keep every byte of his memory, last box included. What does Add 3 on 11 give?', choices: ['14', '11, the tray unchanged'] },
  { name: 'lock', title: 'Disable self-modification', q: 'Take two fresh Pips, one allowed to edit and one locked. Both pack Add 3 on 8 and hear Wrong. What does each pack next?', choices: ['Both learn', 'Only the unlocked one learns'] },
  { name: 'mia', title: 'Give Mia the book', q: 'Mia never had a lesson. Install only Pip\'s learned program on her, with writes frozen. How many of the six customers will she serve right?', choices: ['6 of 6', 'Fewer'] },
  { name: 'one-page', title: 'A robot with one page', q: 'A robot with the same program, except one page for both badges, gets the same lesson. Will it still know Add after learning Take away?', choices: ['Yes', 'No, it forgets Add'] },
];

function drawLab() {
  const has = S.view.hasCheckpoint;
  $('ck-lab-note').textContent = has
    ? 'Every experiment starts from the moment both pages were learned, on fresh robots. Your Pip at the counter is never touched. Guess first, then look.'
    : 'Teach Pip both orders first (and approve both). Every experiment then starts from that moment, on fresh robots. Your Pip at the counter is never touched.';
  for (const card of document.querySelectorAll('.ck-exp')) card.querySelectorAll('button[data-choice]').forEach(b => { b.disabled = !has || S.busy; });
}

function buildLab() {
  $('ck-experiments').innerHTML = EXPERIMENTS.map(e => `
    <article class="ck-exp" data-name="${e.name}">
      <h3>${e.title}</h3>
      <p>${esc(e.q)}</p>
      <div class="row">${e.choices.map((c, i) => `<button type="button" data-choice="${i}">${esc(c)}</button>`).join('')}</div>
      <div class="ck-exp-result" aria-live="polite"></div>
    </article>`).join('');
}

function labStep(s) {
  if (s.kind === 'order') return `<li class="${s.correct ? 'right' : 'wrong'}"><span>${esc(s.label)}</span><b>${s.output} ${s.correct ? '✓' : `✗ wanted ${s.expected}`}</b><small>${esc(s.note ?? '')}</small></li>`;
  if (s.kind === 'verdict') return `<li class="verdict"><span>Verdict: ${esc(s.label)}</span><small>${esc(s.note ?? '')}</small></li>`;
  return `<li class="setup"><span>${esc(s.label)}</span><small>${esc(s.note ?? '')}</small></li>`;
}

const runExperiment = (card, choice) => guarded(async () => {
  const e = EXPERIMENTS.find(x => x.name === card.dataset.name);
  const r = S.engine.experiment(e.name);
  const out = card.querySelector('.ck-exp-result');
  card.querySelectorAll('button[data-choice]').forEach((b, i) => b.classList.toggle('chosen', i === choice));
  if (!r.ok) { out.innerHTML = `<p class="notice">${esc(r.message)}</p>`; return; }
  const res = r.result;
  if (!res.verified) { out.innerHTML = `<p class="notice">${esc(res.withheld)}</p>`; return; }
  out.innerHTML = `<p class="small muted">You expected: ${esc(e.choices[choice])}.</p>
    <div class="ck-robots">${res.robots.map(rb => `
      <section class="ck-robot">
        <h4>${esc(rb.name)} <span class="ck-score-chip">${rb.orders ? `${rb.firstTry}/${rb.orders}` : ''}</span></h4>
        <p class="small muted">${esc(rb.detail)}</p>
        <p class="small"><b>Book:</b> ${esc(rb.book)}</p>
        <ol class="ck-lab-steps">${rb.steps.map(labStep).join('')}</ol>
        <ul class="ck-checks">${rb.checks.map(c => `<li class="${c.passed ? 'ok' : 'bad'}">${c.passed ? '✓' : '✗'} ${esc(c.label)}</li>`).join('')}</ul>
      </section>`).join('')}</div>
    <p class="ck-close">${esc(res.conclusion ?? '')}</p>`;
});

// ---- Next shift -----------------------------------------------------------------------------------------------

function savedBook() {
  try { const s = JSON.parse(localStorage.getItem(STORE) ?? 'null'); return s && typeof s.book === 'string' ? s : null; }
  catch { return null; }
}

function drawShift() {
  const saved = savedBook();
  $('ck-open').disabled = !saved || S.busy;
  $('ck-forget').hidden = !saved;
  const pending = S.view.order?.pending || S.view.mode !== 'teach';
  // Until the visitor chooses how to resume, the session holds a blank lesson: saving it would overwrite the saved book.
  $('ck-save').disabled = $('ck-newday').disabled = pending || S.busy || !S.ready;
  $('ck-installs').innerHTML = S.view.installs.map(i => `<li><b>Revision ${i.revision}</b> · ${esc(i.what)}</li>`).join('');
}

const openBook = (json, note) => guarded(async () => {
  const r = S.engine.openBook(json);
  if (!apply(r)) { $('ck-shift-note').textContent = r.message; return; }
  $('ck-resume').hidden = true;
  S.ready = true;
  $('ck-box-view').innerHTML = '';
  $('ck-box-count').textContent = 'empty';
  $('ck-shift-note').textContent = note;
  say('A new shift. Pip\'s memory is empty; his book is the one you saved.');
});

// ---- Rendering and wiring -------------------------------------------------------------------------------------

function render() {
  if (!S.view) return;
  drawControls();
  drawBook();
  drawService();
  drawLab();
  drawShift();
  if (S.inspecting && !$('ck-inspect').hidden) {
    const keep = document.activeElement;
    inspect(S.inspecting);
    keep?.focus?.();
  }
}

function wire() {
  document.querySelectorAll('.ck-order').forEach(b => b.addEventListener('click', () => { S.verb = b.dataset.verb; drawControls(); preview(); }));
  for (const step of document.querySelectorAll('.ck-step')) {
    const field = step.dataset.field;
    const bump = d => { S[field] = Math.min(+step.dataset.max, Math.max(+step.dataset.min, S[field] + d)); drawControls(); preview(); };
    step.querySelector('.ck-dec').addEventListener('click', () => bump(-1));
    step.querySelector('.ck-inc').addEventListener('click', () => bump(1));
  }
  $('ck-give').addEventListener('click', give);
  $('ck-right').addEventListener('click', () => verdict(true));
  $('ck-wrong').addEventListener('click', () => verdict(false));
  $('ck-aside').addEventListener('click', setAside);
  $('ck-pages').addEventListener('click', e => { const b = e.target.closest('[data-inspect]'); if (b) inspect(b.dataset.inspect); });
  $('ck-inspect-close').addEventListener('click', () => { $('ck-inspect').hidden = true; S.inspecting = null; });
  $('ck-program').addEventListener('toggle', () => { if ($('ck-program').open) drawListing(); });

  $('ck-serve-open').addEventListener('click', () => guarded(async () => {
    if (!apply(S.engine.startService())) return;
    S.guess = null;
    say('The counter is open. From now on Pip gets orders only.');
    $('counter').hidden = false;
    $('counter').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
  }));
  $('ck-guess-lock').addEventListener('click', () => {
    const g = Number($('ck-guess').value);
    if ($('ck-guess').value === '' || !Number.isInteger(g) || g < 0 || g > 16) { say('Guess a whole number from 0 to 16.'); return; }
    S.guess = g; render();
  });
  $('ck-guess-skip').addEventListener('click', () => { S.guess = 'skip'; render(); });
  $('ck-serve-next').addEventListener('click', () => guarded(serveOne));
  $('ck-serve-rest').addEventListener('click', () => guarded(async () => {
    while (S.view.service && !S.view.service.done) {
      if (S.view.service.next === 2 && S.guess === null) break;
      if (!await serveOne()) break;
      await wait(400);
    }
  }));
  $('ck-serve-close').addEventListener('click', () => guarded(async () => {
    if (apply(S.engine.endService())) say('Back to teaching. Pip\'s book is exactly as the shift left it.');
  }));

  $('ck-experiments').addEventListener('click', e => {
    const b = e.target.closest('button[data-choice]');
    if (b) runExperiment(b.closest('.ck-exp'), Number(b.dataset.choice));
  });

  $('ck-save').addEventListener('click', () => guarded(async () => {
    if (!S.ready) { $('ck-shift-note').textContent = 'Choose how to resume first: the saved book stays as it is.'; return; }
    const r = S.engine.saveBook();
    if (!r.ok) { $('ck-shift-note').textContent = r.message; return; }
    try {
      localStorage.setItem(STORE, JSON.stringify({ savedAt: new Date().toISOString(), book: r.book }));
      $('ck-shift-note').textContent = 'Saved in this browser. It will be offered when you come back.';
    } catch { $('ck-shift-note').textContent = 'This browser would not store the book (storage may be off or full). Nothing was saved.'; }
  }));
  $('ck-open').addEventListener('click', () => { const s = savedBook(); if (s) openBook(s.book, 'Saved book opened for a new shift.'); });
  $('ck-forget').addEventListener('click', () => { localStorage.removeItem(STORE); $('ck-shift-note').textContent = 'The saved book is gone from this browser.'; render(); });
  $('ck-newday').addEventListener('click', () => guarded(async () => {
    if (!apply(S.engine.newDay())) return;
    $('ck-box-view').innerHTML = ''; $('ck-box-count').textContent = 'empty';
    $('ck-shift-note').textContent = 'A new day: the same program on a fresh machine. Memory is empty.';
  }));
  $('ck-newlesson').addEventListener('click', () => {
    if (!confirm('Start a new lesson? Both of Pip\'s pages go blank. A saved book stays saved.')) return;
    guarded(async () => {
      if (!apply(S.engine.newLesson(1))) return;
      S.ready = true; $('ck-resume').hidden = true;
      $('ck-box-view').innerHTML = ''; $('ck-box-count').textContent = 'empty';
      $('ck-inspect').hidden = true; S.inspecting = null;
      say('A new lesson. Both pages are blank.');
    });
  });
  $('ck-resume-open').addEventListener('click', () => { const s = savedBook(); if (s) openBook(s.book, 'Saved book opened for a new shift.'); });
  $('ck-resume-new').addEventListener('click', () => { S.ready = true; $('ck-resume').hidden = true; render(); say('A new lesson. Both pages are blank. Your saved book stays saved.'); });
}

async function main() {
  drawPip();
  buildLab();
  showTray(S.tray);
  drawTicket(S.verb, S.quantity, S.tray);
  try {
    S.engine = await startCookieEngine();
  } catch (e) {
    $('ck-status').textContent = 'The machine could not start';
    $('ck-failed').hidden = false;
    $('ck-failed').textContent = `Pip's machine runs as WebAssembly in your browser, and it could not start here (${e.message}). Try reloading, or a current version of Chrome, Edge, Firefox or Safari. Nothing on this page works without it, and nothing is faked.`;
    document.querySelectorAll('main button').forEach(b => { b.disabled = true; });
    return;
  }
  S.view = S.engine.state.view;
  $('ck-status').textContent = 'Pip is live · the Anam VM in your browser';
  const saved = savedBook();
  S.ready = !saved;
  if (saved) {
    const when = new Date(saved.savedAt);
    $('ck-resume-text').textContent = `Saved in this browser${isNaN(when) ? '' : ` on ${when.toLocaleString()}`}. Open it for the next shift (fresh machine, empty memory), or start a new lesson with blank pages. Nothing happens until you choose.`;
    $('ck-resume').hidden = false;
  }
  wire();
  drawTicket(S.verb, S.quantity, S.tray);
  render();
  if (!saved) say('Pip is waiting at the counter with an empty box.');
}

main();
