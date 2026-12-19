// A player for one recorded activation: program listing, PC, eight registers and 256 bytes of RAM.
// Shared by Adam's "machine, step by step" and the Circuit Designer. It never executes anything: it only moves a
// replay cursor over a recording rebuilt and checked in C# (TraceBuilder).
// Position 0 is the moment the message arrives; position i is the state right after instruction i ran.

const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;');

export function createTracePlayer(host, options = {}) {
  const cellClass = options.cellClass ?? (() => '');
  const cellTitle = options.cellTitle ?? (i => `RAM[${i}]`);
  const showValue = options.showValue ?? ((i, v) => String(v));
  const arrival = options.arrival ?? (t => `The neuron wakes up with the RAM it kept from last time. Registers start at zero.`);
  const P = { trace: null, lines: [], pos: 0, timer: null, lineByPc: new Map() };

  host.innerHTML = `
    <div class="mx-player" tabindex="0" aria-label="Instruction player. Use the arrow keys to step, Home and End to jump, Space to play.">
      <button type="button" data-step="first" aria-label="First step">⏮</button>
      <button type="button" data-step="prev" aria-label="Previous instruction">◀</button>
      <button type="button" data-step="play" class="mx-play" aria-label="Play">▶ Play</button>
      <button type="button" data-step="next" aria-label="Next instruction">▶</button>
      <button type="button" data-step="last" aria-label="Last step">⏭</button>
      <input type="range" class="mx-range" min="0" value="0" aria-label="Replay position">
      <span class="mx-count" aria-live="polite"></span>
    </div>
    <div class="mx-now"></div>
    ${options.slot ? '<div class="mx-slot"></div>' : ''}
    <div class="mx-panels">
      <section class="mx-panel mx-prog"><h4>Program <span class="muted mx-prog-note"></span></h4><ol class="mx-listing"></ol></section>
      <section class="mx-panel mx-regs"><h4>Registers</h4><div class="mx-reg-out"></div>
        <h4 class="mx-ram-h">RAM <span class="muted">(256 bytes)</span></h4><div class="mx-ram" role="table" aria-label="Neuron RAM, 16 by 16"></div>
        ${options.legend ?? ''}</section>
    </div>`;

  const q = sel => host.querySelector(sel);
  const listing = q('.mx-listing');
  const ram = q('.mx-ram');
  ram.innerHTML = Array.from({ length: 256 }, (_, i) => `<span role="cell" class="${cellClass(i)}" title="${esc(cellTitle(i))}"></span>`).join('');
  const cells = [...ram.children];
  const range = q('.mx-range');

  function stop() {
    if (P.timer) clearInterval(P.timer);
    P.timer = null;
    const b = q('[data-step="play"]');
    b.textContent = '▶ Play'; b.setAttribute('aria-label', 'Play');
  }

  function play() {
    if (!P.trace) return;
    if (P.timer) { stop(); return; }
    if (P.pos >= P.trace.steps.length) P.pos = 0;
    const b = q('[data-step="play"]');
    b.textContent = '❚❚ Pause'; b.setAttribute('aria-label', 'Pause');
    P.timer = setInterval(() => {
      if (P.pos >= P.trace.steps.length) { stop(); return; }
      P.pos++; draw();
    }, reduced ? 700 : 260);
  }

  function go(pos) {
    if (!P.trace) return;
    P.pos = Math.max(0, Math.min(P.trace.steps.length, pos));
    draw();
  }

  function load(trace, lines, { pos = 0 } = {}) {
    stop();
    P.trace = trace;
    P.lines = lines ?? [];
    const mapped = P.lines.some(l => l.sourceLine != null);
    listing.innerHTML = P.lines.map(l => `<li data-pc="${l.pc}" class="${l.isTarget ? 'target' : ''}">` +
      `${mapped ? `<span class="ln" title="Source line">${l.sourceLine ?? ''}</span>` : ''}<span class="pc">@${l.pc}</span>` +
      `${l.labels?.length ? `<span class="lbl">${l.labels.map(esc).join(': ')}:</span>` : ''}<code>${esc(l.text)}</code></li>`).join('');
    P.lineByPc = new Map([...listing.children].map(li => [Number(li.dataset.pc), li]));
    q('.mx-prog-note').textContent = `(${P.lines.length} instructions${mapped ? ', with source lines' : ''})`;
    P.pos = Math.max(0, Math.min(trace?.steps.length ?? 0, pos));
    draw();
  }

  function draw() {
    const t = P.trace;
    if (!t) return;
    const n = t.steps.length;
    range.max = String(n); range.value = String(P.pos);
    q('.mx-count').textContent = P.pos === 0 ? `arrives · 0 / ${n}` : `step ${P.pos} / ${n}`;

    const mem = t.ramBefore.slice();
    const touched = new Set();
    for (let i = 0; i < P.pos; i++) {
      const s = t.steps[i];
      if (s.writeAddress != null) { mem[s.writeAddress] = s.writeAfter; touched.add(s.writeAddress); }
    }
    const cur = P.pos > 0 ? t.steps[P.pos - 1] : null;
    // A last step whose result the audit does not confirm has no registersAfter: show it as unknown.
    const unknown = cur && !cur.registersAfter;
    const regs = cur ? (cur.registersAfter ?? cur.registers.map(() => null)) : [0, 0, 0, 0, 0, 0, 0, 0];
    const prevRegs = cur ? cur.registers : regs;
    const line = cur ? P.lines.find(l => l.pc === cur.pc) : null;
    const lastFault = cur && P.pos === n && t.fault ? `<span class="mx-fault">Fault here: ${esc(t.fault)}</span>` : '';
    q('.mx-now').innerHTML = cur
      ? `<code class="mx-instr"><span class="pc">@${cur.pc}</span>${line?.sourceLine != null ? `<span class="ln">line ${line.sourceLine}</span>` : ''} ${esc(cur.text)}</code><span class="mx-gloss">${esc(cur.gloss)}</span>${lastFault}`
      : `<code class="mx-instr">input ${t.input}</code><span class="mx-gloss">${esc(arrival(t))}</span>`;

    q('.mx-reg-out').innerHTML = `<div class="mx-reg-grid">${regs.map((v, i) =>
      v == null ? `<span class="unknown" title="Not recorded: the activation ended before the next instruction"><b>R${i}</b>?</span>`
        : `<span class="${v !== prevRegs[i] ? 'changed' : ''}"><b>R${i}</b>${v}</span>`).join('')}</div>${unknown
      ? '<p class="mx-unknown">Registers after this step were not recorded: the activation ended here, so nothing confirms the result.</p>' : ''}`;

    cells.forEach((c, i) => {
      c.textContent = showValue(i, mem[i]);
      c.classList.toggle('touched', touched.has(i));
      c.classList.toggle('now', cur?.writeAddress === i);
      c.classList.toggle('zero', mem[i] === 0);
    });

    const ran = new Set(t.steps.slice(0, P.pos).map(s => s.pc));
    for (const [pc, li] of P.lineByPc) {
      li.classList.toggle('ran', ran.has(pc));
      li.classList.toggle('cur', cur?.pc === pc);
    }
    const li = cur && P.lineByPc.get(cur.pc);
    if (li) {
      const top = li.offsetTop;   // the list is the offset parent (position: relative)
      if (top < listing.scrollTop || top > listing.scrollTop + listing.clientHeight - li.offsetHeight)
        listing.scrollTop = top - listing.clientHeight / 2;
    }
    options.onMove?.(P.pos, cur);
  }

  host.addEventListener('click', e => {
    const b = e.target.closest('button[data-step]');
    if (!b) return;
    const s = b.dataset.step;
    if (s === 'play') play();
    else { stop(); go(s === 'first' ? 0 : s === 'last' ? Infinity : P.pos + (s === 'next' ? 1 : -1)); }
  });
  range.addEventListener('input', () => { stop(); go(Number(range.value)); });
  q('.mx-player').addEventListener('keydown', e => {
    if (e.target === range) return;   // the slider handles its own arrows
    const k = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    if (k) { stop(); go(P.pos + k); e.preventDefault(); }
    else if (e.key === 'Home') { stop(); go(0); e.preventDefault(); }
    else if (e.key === 'End') { stop(); go(Infinity); e.preventDefault(); }
    else if (e.key === ' ' && e.target.tagName !== 'BUTTON') { play(); e.preventDefault(); }
  });

  return {
    load, go, stop,
    get pos() { return P.pos; },
    get trace() { return P.trace; },
    focus() { q('.mx-player').focus(); },
  };
}
