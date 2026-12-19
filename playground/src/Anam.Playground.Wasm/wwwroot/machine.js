// "The machine, step by step": a player for one recorded activation of Adam's neuron.
// Everything shown comes from the learner's own audit rows, rebuilt and verified in C# (NeuronTrace).
// Position 0 is the moment the spike arrives; position i is the state right after instruction i ran.

const CARDS = ['red circle', 'red square', 'blue circle', 'blue square'];
const SIGNED_CELLS = new Set([0, 1, 2]);
const GROUP = { 0: 'g-pref', 1: 'g-votes', 2: 'g-votes', 7: 'g-fore', 8: 'g-fore', 9: 'g-card', 10: 'g-card', 11: 'g-card', 12: 'g-card' };
const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;

const asSigned = v => (v > 127 ? v - 256 : v);
const show = (addr, v) => (SIGNED_CELLS.has(addr) ? String(asSigned(v)).replace('-', '−') : String(v));
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');

export function createMachineView(host, engine) {
  const program = engine.program();
  if (!program.ok) throw new Error(program.message);
  const lines = program.lines;
  const names = program.ram;

  const V = { version: -1, split: false, who: 'adam', kind: 'answer', trace: null, other: null, pos: 0, timer: null, diverge: null };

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
    <div id="mx-body">
      <div class="mx-player" id="mx-player" tabindex="0" aria-label="Instruction player. Use the arrow keys to step, Home and End to jump, Space to play.">
        <button type="button" data-step="first" aria-label="First step">⏮</button>
        <button type="button" data-step="prev" aria-label="Previous instruction">◀</button>
        <button type="button" data-step="play" class="mx-play" aria-label="Play">▶ Play</button>
        <button type="button" data-step="next" aria-label="Next instruction">▶</button>
        <button type="button" data-step="last" aria-label="Last step">⏭</button>
        <input type="range" id="mx-range" min="0" value="0" aria-label="Position in the recording">
        <span class="mx-count" id="mx-count" aria-live="polite"></span>
      </div>
      <div class="mx-now" id="mx-now"></div>
      <p class="mx-diverge" id="mx-diverge" hidden></p>
      <div class="mx-panels">
        <section class="mx-panel mx-prog"><h4>Program <span class="muted">(${lines.length} instructions, frozen)</span></h4><ol id="mx-listing"></ol></section>
        <section class="mx-panel mx-regs"><h4>Registers</h4><div id="mx-regs"></div>
          <h4 class="mx-ram-h">RAM <span class="muted">(256 bytes)</span></h4><div class="mx-ram" id="mx-ram" role="table" aria-label="Neuron RAM, 16 by 16"></div>
          <ul class="mx-legend">
            <li><i class="g-pref"></i>0 preference</li><li><i class="g-votes"></i>1–2 votes</li>
            <li><i class="g-fore"></i>7–8 forecasts</li><li><i class="g-card"></i>9–12 card and waiting flag</li>
          </ul></section>
      </div>
    </div>`;

  const q = id => host.querySelector(id);
  const listing = q('#mx-listing');
  listing.innerHTML = lines.map(l => `<li data-pc="${l.pc}" class="${l.isTarget ? 'target' : ''}"><span class="pc">@${l.pc}</span><code>${esc(l.text)}</code></li>`).join('');
  const lineByPc = new Map([...listing.children].map(li => [Number(li.dataset.pc), li]));
  const ram = q('#mx-ram');
  ram.innerHTML = Array.from({ length: 256 }, (_, i) =>
    `<span role="cell" class="${GROUP[i] ?? ''}" title="RAM[${i}]${names[i] ? ' ' + names[i] : ''}" data-i="${i}"></span>`).join('');
  const cells = [...ram.children];
  const range = q('#mx-range');

  function stop() {
    if (V.timer) clearInterval(V.timer);
    V.timer = null;
    const b = q('[data-step="play"]');
    b.textContent = '▶ Play'; b.setAttribute('aria-label', 'Play');
  }

  function play() {
    if (!V.trace) return;
    if (V.timer) { stop(); return; }
    if (V.pos >= V.trace.steps.length) V.pos = 0;
    const b = q('[data-step="play"]');
    b.textContent = '❚❚ Pause'; b.setAttribute('aria-label', 'Pause');
    V.timer = setInterval(() => {
      if (V.pos >= V.trace.steps.length) { stop(); return; }
      V.pos++; draw();
    }, reduced ? 700 : 260);
  }

  function go(pos) {
    if (!V.trace) return;
    V.pos = Math.max(0, Math.min(V.trace.steps.length, pos));
    draw();
  }

  function load(keepPos = false) {
    stop();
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
    V.pos = keepPos ? Math.min(V.pos, V.trace?.steps.length ?? 0) : 0;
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
    const n = t.steps.length;
    const input = t.input < 4 ? `card ${CARDS[t.input]} (spike ${t.input})` : `lesson “${t.input === 4 ? 'Stand' : 'Sit'}” (spike ${t.input})`;
    q('#mx-summary').innerHTML = `${V.split ? (V.who === 'a' ? 'Copy A' : 'Copy B') : 'Adam'} · ${input} · ${n} instructions ·
      <span class="ok" title="Replaying the recorded writes over RAM-before reproduces the machine's RAM-after, and every step follows from the one before.">✓ replay matches the machine</span>`;

    range.max = String(n); range.value = String(V.pos);
    q('#mx-count').textContent = V.pos === 0 ? `spike arrives · 0 / ${n}` : `step ${V.pos} / ${n}`;

    // State after V.pos instructions.
    const mem = t.ramBefore.slice();
    const touched = new Set();
    for (let i = 0; i < V.pos; i++) {
      const s = t.steps[i];
      if (s.writeAddress != null) { mem[s.writeAddress] = s.writeAfter; touched.add(s.writeAddress); }
    }
    const cur = V.pos > 0 ? t.steps[V.pos - 1] : null;
    const regs = cur ? cur.registersAfter : [0, 0, 0, 0, 0, 0, 0, 0];
    const prevRegs = cur ? cur.registers : regs;

    q('#mx-now').innerHTML = cur
      ? `<code class="mx-instr"><span class="pc">@${cur.pc}</span> ${esc(cur.text)}</code><span class="mx-gloss">${esc(cur.gloss)}</span>`
      : `<code class="mx-instr">spike ${t.input}</code><span class="mx-gloss">The neuron wakes up with the RAM it kept from last time. Registers start at zero.</span>`;

    const dv = q('#mx-diverge');
    dv.hidden = V.diverge == null;
    if (V.diverge != null) {
      dv.innerHTML = `A and B run the same ${V.diverge.at} instructions. At <code>@${V.diverge.pc} ${esc(V.diverge.text)}</code> they part: ${V.diverge.detail}
        <button type="button" class="text-btn" data-goto="${V.diverge.at}">Jump there</button>`;
    }

    q('#mx-regs').innerHTML = `<div class="mx-reg-grid">${regs.map((v, i) =>
      `<span class="${v !== prevRegs[i] ? 'changed' : ''}"><b>R${i}</b>${v}</span>`).join('')}</div>`;

    cells.forEach((c, i) => {
      c.textContent = show(i, mem[i]);
      c.classList.toggle('touched', touched.has(i));
      c.classList.toggle('now', cur?.writeAddress === i);
      c.classList.toggle('zero', mem[i] === 0);
    });

    const ran = new Set(t.steps.slice(0, V.pos).map(s => s.pc));
    for (const [pc, li] of lineByPc) {
      li.classList.toggle('ran', ran.has(pc));
      li.classList.toggle('cur', cur?.pc === pc);
    }
    const li = cur && lineByPc.get(cur.pc);
    if (li) {
      const top = li.offsetTop;   // the list is the offset parent (position: relative)
      if (top < listing.scrollTop || top > listing.scrollTop + listing.clientHeight - li.offsetHeight)
        listing.scrollTop = top - listing.clientHeight / 2;
    }
  }

  host.addEventListener('click', e => {
    const b = e.target.closest('button');
    if (!b) return;
    if (b.dataset.kind) { V.kind = b.dataset.kind; load(); }
    else if (b.dataset.who) { V.who = b.dataset.who; load(true); }   // same step, other copy: easy to compare
    else if (b.dataset.goto) { stop(); go(Number(b.dataset.goto)); }
    else if (b.dataset.step) {
      const s = b.dataset.step;
      if (s === 'play') play();
      else { stop(); go(s === 'first' ? 0 : s === 'last' ? Infinity : V.pos + (s === 'next' ? 1 : -1)); }
    }
  });
  range.addEventListener('input', () => { stop(); go(Number(range.value)); });
  q('#mx-player').addEventListener('keydown', e => {
    if (e.target === range) return;   // the slider handles its own arrows
    const k = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (k) { stop(); go(V.pos + k); e.preventDefault(); }
    else if (e.key === 'Home') { stop(); go(0); e.preventDefault(); }
    else if (e.key === 'End') { stop(); go(Infinity); e.preventDefault(); }
    else if (e.key === ' ' && e.target.tagName !== 'BUTTON') { play(); e.preventDefault(); }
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
    stop,
  };
}
