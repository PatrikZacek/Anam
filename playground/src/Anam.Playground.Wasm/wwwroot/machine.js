// "The machine, step by step": Adam's recordings in the shared instruction player (trace-player.js).
// Everything shown comes from the learner's own audit rows, rebuilt and verified in C# (NeuronTrace).
// This file adds what is specific to Adam: which recording, which copy, cell names, and where A and B part.

import { createTracePlayer } from './trace-player.js?v=dev';

const CARDS = ['red circle', 'red square', 'blue circle', 'blue square'];
const SIGNED_CELLS = new Set([0, 1, 2]);
const GROUP = { 0: 'g-pref', 1: 'g-votes', 2: 'g-votes', 7: 'g-fore', 8: 'g-fore', 9: 'g-card', 10: 'g-card', 11: 'g-card', 12: 'g-card' };

const asSigned = v => (v > 127 ? v - 256 : v);
const show = (addr, v) => (SIGNED_CELLS.has(addr) ? String(asSigned(v)).replace('-', '−') : String(v));
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');

export function createMachineView(host, engine) {
  const program = engine.program();
  if (!program.ok) throw new Error(program.message);
  const lines = program.lines;
  const names = program.ram;

  const V = { version: -1, split: false, who: 'adam', kind: 'answer', trace: null, diverge: null };

  host.innerHTML = `
    <div class="mx-bar">
      <div class="seg" role="group" aria-label="Which recording" id="mx-kind">
        <button type="button" data-kind="answer">The answer</button>
        <button type="button" data-kind="lesson">The lesson</button>
      </div>
      <div class="seg" role="group" aria-label="Which copy" id="mx-who" hidden>
        <button type="button" data-who="a">Copy A</button>
        <button type="button" data-who="b">Copy B</button>
      </div>
    </div>
    <p class="mx-summary" id="mx-summary"></p>
    <div id="mx-body"></div>`;

  const q = id => host.querySelector(id);
  const player = createTracePlayer(q('#mx-body'), {
    slot: true,
    cellClass: i => GROUP[i] ?? '',
    cellTitle: i => `RAM[${i}]${names[i] ? ' ' + names[i] : ''}`,
    showValue: show,
    legend: `<ul class="mx-legend">
      <li><i class="g-pref"></i>0 preference</li><li><i class="g-votes"></i>1–2 votes</li>
      <li><i class="g-fore"></i>7–8 forecasts</li><li><i class="g-card"></i>9–12 card and waiting flag</li></ul>`,
  });
  const slot = q('.mx-slot');

  function load(keepPos = false) {
    const pos = keepPos ? player.pos : 0;
    const r = engine.trace(V.split ? V.who : 'adam', V.kind);
    V.trace = r.ok ? r.trace : null;
    V.diverge = null;
    if (V.split && V.trace && V.kind === 'answer') {
      const o = engine.trace(V.who === 'a' ? 'b' : 'a', 'answer');
      const other = o.ok ? o.trace : null;
      if (other && other.input === V.trace.input) {
        const n = Math.min(other.steps.length, V.trace.steps.length);
        let k = 0;
        while (k < n && other.steps[k].pc === V.trace.steps[k].pc) k++;
        if (k > 0 && k < n) {
          // The last shared instruction is the branch; say which register each copy carried into it.
          const branch = V.trace.steps[k - 1];
          const reg = /^JZ R(\d)/.exec(branch.text);
          const mine = V.who === 'a' ? 'A' : 'B', theirs = V.who === 'a' ? 'B' : 'A';
          V.diverge = { at: k, text: branch.text, pc: branch.pc,
            detail: reg ? `${mine} has R${reg[1]} = ${branch.registers[reg[1]]}, ${theirs} has R${reg[1]} = ${other.steps[k - 1].registers[reg[1]]}.` : '' };
        }
      }
    }
    if (V.trace) player.load(V.trace, lines, { pos });
    else player.stop();
    draw();
  }

  function draw() {
    for (const b of host.querySelectorAll('[data-kind]')) b.setAttribute('aria-pressed', String(b.dataset.kind === V.kind));
    for (const b of host.querySelectorAll('[data-who]')) b.setAttribute('aria-pressed', String(b.dataset.who === V.who));
    q('#mx-who').hidden = !V.split;
    const t = V.trace;
    q('#mx-body').hidden = !t;
    if (!t) {
      q('#mx-summary').textContent = V.kind === 'answer'
        ? 'Show a card to record how the neuron answers it.'
        : 'Answer the card to record the lesson.';
      return;
    }
    const input = t.input < 4 ? `card ${CARDS[t.input]} (spike ${t.input})` : `lesson “${t.input === 4 ? 'Stand' : 'Sit'}” (spike ${t.input})`;
    q('#mx-summary').innerHTML = `${V.split ? (V.who === 'a' ? 'Copy A' : 'Copy B') : 'Adam'} · ${input} · ${t.steps.length} instructions ·
      <span class="ok" title="Replaying the recorded writes over RAM-before reproduces the machine's RAM-after, and every step follows from the one before.">✓ replay matches the machine</span>`;
    slot.hidden = V.diverge == null;
    slot.className = 'mx-slot mx-diverge';
    slot.innerHTML = V.diverge == null ? '' : `A and B run the same ${V.diverge.at} instructions. At <code>@${V.diverge.pc} ${esc(V.diverge.text)}</code> they part: ${V.diverge.detail}
      <button type="button" class="text-btn" data-goto="${V.diverge.at}">Jump there</button>`;
  }

  host.addEventListener('click', e => {
    const b = e.target.closest('button');
    if (!b) return;
    if (b.dataset.kind) { V.kind = b.dataset.kind; load(); }
    else if (b.dataset.who) { V.who = b.dataset.who; load(true); }   // same step, other copy: easy to compare
    else if (b.dataset.goto) { player.stop(); player.go(Number(b.dataset.goto)); }
  });

  return {
    /** Re-read the recordings after the learner changed. `latest` is the activation that just happened. */
    refresh(version, split, latest) {
      if (version === V.version && split === V.split) return;
      const splitChanged = split !== V.split;
      V.version = version; V.split = split;
      if (splitChanged) V.who = 'a';
      if (latest) V.kind = latest;
      load();
    },
    stop: () => player.stop(),
  };
}
