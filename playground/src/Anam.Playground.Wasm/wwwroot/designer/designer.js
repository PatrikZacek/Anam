// Circuit Designer. JavaScript owns the design, the interaction and the presentation.
// C# (CircuitExports → CircuitSession) owns assembly, validation, scheduling, execution and replay.
// Nothing here decides what a neuron outputs: every value shown comes back from the machine.

import { startCircuitEngine } from '../engine.js?v=dev';
import { createTracePlayer } from '../trace-player.js?v=dev';

const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const TICK_MS = reduced ? 350 : 650;
const MAX_TIMELINE = 300;
const NODE_W = 176, NODE_H = 86;
const $ = id => document.getElementById(id);
const esc = s => String(s ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;');
const clone = o => JSON.parse(JSON.stringify(o));

const el = {
  question: $('dz-question'), example: $('dz-example'), status: $('dz-status'), hint: $('dz-hint'),
  input: $('dz-input'), send: $('dz-send'), suggest: $('dz-suggest'), step: $('dz-step'), play: $('dz-play'), reset: $('dz-reset'),
  clock: $('dz-clock'), canvas: $('dz-canvas'), edges: $('dz-edges'), packets: $('dz-packets'), nodes: $('dz-nodes'), say: $('dz-say'),
  nodeH: $('dz-node-h'), node: $('dz-node'), timeline: $('dz-timeline'),
  insMeta: $('dz-ins-meta'), why: $('dz-why'), player: $('dz-player'), dialog: $('dz-confirm'),
};

// ---- State -----------------------------------------------------------------------------------

const S = {
  engine: null,
  examples: [], reference: [], limits: null,
  design: null,          // the working design (what the editor shows)
  built: null,           // the design of the live machine's current revision
  exampleKey: null, pristine: null,   // the example as shipped, to know whether it was edited
  snapshot: null,
  selected: null,        // node id
  errors: [],            // build errors of the last attempt
  buildNote: '',         // what the last build did
  events: [],            // bounded timeline
  round: 0,              // correlation of the latest input
  rounds: 0,             // inputs sent since the last fresh build
  playing: true,
  timer: null,
  inspected: null,       // { activationId, trace }
  highlight: null,       // { from, to } wire, or node id
  busy: false,
};

// ---- Engine ----------------------------------------------------------------------------------

function snapshotFrom(r) { if (r?.snapshot) S.snapshot = r.snapshot; }

function applyDesign(fresh) {
  const r = S.engine.apply(S.design, fresh);
  if (!r.ok) { S.errors = [{ message: r.message }]; return false; }
  snapshotFrom(r);
  if (!r.build.ok) { S.errors = r.build.errors; S.buildCode = r.build.code; return false; }
  S.errors = []; S.buildCode = null;
  S.built = clone(S.design);
  if (r.build.mode === 'fresh') {
    S.events = []; S.round = 0; S.rounds = 0; S.inspected = null;
    S.buildNote = 'Fresh machine: memory, queue and clock start empty.';
  } else {
    S.buildNote = 'Rebuilt. Memory kept: every neuron keeps its RAM. Reset execution if a program now reads a cell differently.';
  }
  return true;
}

function ingest(events) {
  for (const e of events) {
    if (e.kind === 'input') { S.round = e.correlation; S.rounds++; }
    S.events.push(e);
  }
  if (S.events.length > MAX_TIMELINE) S.events.splice(0, S.events.length - MAX_TIMELINE);
}

const dirty = () => JSON.stringify(semantic(S.design)) !== JSON.stringify(semantic(S.built));
function semantic(d) {
  if (!d) return null;
  return { nodes: d.nodes.map(n => [n.id, n.source]), edges: d.edges.map(e => [e.from, e.to]) };
}

function sendByte() {
  if (S.busy || !S.engine) return;
  // Read the raw text: Number('') is 0, and a blank field must never send a real zero byte.
  const raw = el.input.value.trim();
  const v = /^\d{1,3}$/.test(raw) ? Number(raw) : NaN;
  if (!(v >= 0 && v <= 255)) { say('Type a whole number from 0 to 255.'); el.input.focus(); return; }
  if (dirty()) { say('Rebuild first: the machine is still running the previous version of your edits.'); return; }
  const r = S.engine.send(v);
  if (!r.ok) { say(r.message); return; }
  snapshotFrom(r);
  ingest(r.events);
  if (!r.sent) { say(r.message); render(); return; }
  say(`Sent ${v} to ${nameOf(S.design.input)}. It arrives at tick ${S.snapshot.tick + 1}.`);
  S.playing = true;
  render();
  schedule();
}

// Only the entry point changes: programs, RAM and unbuilt edits stay as they are. The page follows the machine.
function setInput(id) {
  const r = S.engine.setInput(id);
  if (!r.ok || !r.set) { say(r.message); render(); return; }
  snapshotFrom(r);
  S.design.input = id;
  S.built.input = id;
  say(`${nameOf(id)} now receives the input.`);
  render();
}

function stepTick() {
  if (!S.engine || !S.snapshot?.pending) return false;
  const r = S.engine.step();
  if (!r.ok) { say(r.message); stopTimer(); render(); return false; }
  snapshotFrom(r);
  ingest(r.events);
  if (!r.stepped) { say(r.message); stopTimer(); render(); return false; }
  describeTick(r.events);
  if (r.events.some(e => e.kind === 'activation' && e.fault)) { S.playing = false; stopTimer(); }
  render();
  afterRound();
  return true;
}

function schedule() {
  stopTimer();
  if (!S.playing || !S.snapshot?.pending) return;
  S.timer = setTimeout(() => { if (stepTick()) schedule(); }, TICK_MS);
}
function stopTimer() { if (S.timer) clearTimeout(S.timer); S.timer = null; }

// ---- Words -----------------------------------------------------------------------------------

const nameOf = id => id === 'input' ? 'Input' : (S.design?.nodes.find(n => n.id === id)?.name ?? S.built?.nodes.find(n => n.id === id)?.name ?? id);
function say(text) { el.say.textContent = text; }

function describeTick(events) {
  const parts = [];
  for (const e of events) {
    if (e.kind === 'accepted') parts.push(`${nameOf(e.to)} received ${e.payload}${e.from === 'input' ? ' from the input' : ` from ${nameOf(e.from)}`}`);
    else if (e.kind === 'rejected') parts.push(`${nameOf(e.to)} rejected ${e.payload} from ${nameOf(e.from)} (${e.reason})`);
    else if (e.kind === 'queued') parts.push(`${nameOf(e.from)} sent ${e.payload} toward ${nameOf(e.to)}`);
    else if (e.kind === 'activation' && e.fault) parts.push(`${nameOf(e.from)} faulted: ${e.fault}`);
  }
  if (parts.length) say(`Tick ${S.snapshot.tick}: ${parts.join('; ')}.`);
}

// After a round drains: the first-minute hints for the threshold example.
function afterRound() {
  if (S.snapshot?.pending) return;
  if (S.exampleKey !== 'threshold') { el.hint.hidden = true; return; }
  const lamp = roundStatus('lamp');
  if (!lamp?.delivered || lamp.cls === 'fault') { el.hint.hidden = true; return; }
  // The challenge claims only what the timeline shows: a 7 that left the lamp off with the shipped threshold,
  // then a 7 that turned it on after the threshold program changed.
  const input = S.events.find(e => e.kind === 'input' && e.correlation === S.round)?.payload;
  const shipped = S.pristine?.nodes.find(n => n.id === 'threshold')?.source;
  const running = S.built?.nodes.find(n => n.id === 'threshold')?.source;
  const original = running === shipped;
  const on = lamp.value !== 0;
  if (!on && input === 7 && original) S.offWith7 = true;
  el.hint.hidden = false;
  if (!on && input === 7 && original) {
    el.hint.innerHTML = `The lamp received 0, so it stays off. <b>Hint:</b> open Threshold and change <code>CONST R1 7</code> to <code>CONST R1 6</code>, then Rebuild and send 7 again.
      <button type="button" class="text-btn" data-act="show-hint">Show me</button>`;
  } else if (on && input === 7 && !original && S.offWith7) {
    el.hint.innerHTML = `The lamp is on. The input is still 7; only the Threshold program changed. <button type="button" class="primary small" data-act="see-why">See why</button>
      <span class="dz-hint-more">Then <button type="button" class="text-btn" data-act="focus-example">try another circuit</button>.</span>`;
  } else {
    el.hint.innerHTML = `The lamp received ${lamp.value}, so it is ${on ? 'on' : 'off'}${input != null ? ` (input ${input})` : ''}.${on ? ' <button type="button" class="text-btn" data-act="see-why">See why</button>' : ''}`;
  }
}

// ---- Round status per node: delivery is read from activations, never guessed from memory -------

function roundStatus(id) {
  const node = S.design?.nodes.find(n => n.id === id);
  const state = S.snapshot?.nodes?.find(n => n.id === id);
  if (!node) return null;
  const acts = S.events.filter(e => e.kind === 'activation' && e.from === id && e.correlation === S.round);
  const last = acts.at(-1);
  const value = state?.watchValue;
  if (S.rounds === 0) return { text: 'No signal yet', cls: 'idle', delivered: false, value };
  if (!last) {
    const inFlight = S.snapshot?.pending > 0;
    const kept = node.watch != null && value ? ` · still shows ${value} from earlier` : '';
    return { text: inFlight ? 'Waiting…' : `No delivery${kept}`, cls: inFlight ? 'wait' : 'none', delivered: false, value };
  }
  if (last.fault) return { text: `Fault: ${last.fault}`, cls: 'fault', delivered: true, value, activation: last };
  let text = `Received ${last.payload}`;
  if (node.display === 'lamp') text += value ? ' · On' : ' · Off';
  else if (node.display === 'number' && node.watch != null) text += ` · RAM[${node.watch}] = ${value}`;
  if (acts.length > 1) text += ` · ran ${acts.length}×`;
  return { text, cls: node.display === 'lamp' && value ? 'on' : 'got', delivered: true, value, activation: last };
}

// ---- Render ----------------------------------------------------------------------------------

function render() {
  renderRun();
  renderCanvas();
  renderSide();
  renderTimeline();
}

function renderRun() {
  const snap = S.snapshot;
  const inputName = S.design?.input ? nameOf(S.design.input) : null;
  const isDirty = S.design && dirty();
  el.send.textContent = inputName ? `Send to ${inputName}` : 'Send (choose an input)';
  const pending = snap?.pending ?? 0;
  el.send.disabled = !S.engine || !inputName || pending > 0 || !!snap?.halted || !!snap?.fault || isDirty;
  el.send.title = pending > 0 ? 'Each input is one round. Let this round finish first.' : snap?.fault ? 'A neuron faulted. Fix and rebuild, or reset.' : isDirty ? 'Rebuild to run your edits.' : '';
  el.step.disabled = !pending || !!snap?.halted;
  el.play.disabled = !pending || !!snap?.halted;
  el.play.textContent = S.playing && pending ? 'Pause' : 'Play';
  el.reset.disabled = !S.engine || !S.built;
  const parts = [`Live clock: tick ${snap?.tick ?? 0}`, `${pending} message${pending === 1 ? '' : 's'} traveling`, `revision ${snap?.revision ?? 0}`];
  if (isDirty) parts.push('<b class="warn">edited · rebuild to run</b>');
  if (snap?.halted) parts.push(`<b class="bad">stopped: ${esc(snap.halted)}</b>`);
  else if (snap?.fault) parts.push(`<b class="bad">faulted: ${esc(snap.fault)} Fix and rebuild, or reset, to send again.</b>`);
  el.clock.innerHTML = parts.join(' · ');
}

function bounds() {
  const ns = S.design.nodes;
  const minX = Math.min(...ns.map(n => n.x)) - 125, minY = Math.min(...ns.map(n => n.y)) - 50;
  const maxX = Math.max(...ns.map(n => n.x)) + NODE_W + 40, maxY = Math.max(...ns.map(n => n.y)) + NODE_H + 60;
  return { minX, minY, w: maxX - minX, h: maxY - minY };
}

function wirePath(a, b) {
  const x1 = a.x + NODE_W, y1 = a.y + NODE_H / 2, x2 = b.x, y2 = b.y + NODE_H / 2;
  if (x2 > x1 + 20) {
    const dx = (x2 - x1) / 2;
    return { d: `M${x1},${y1} C${x1 + dx},${y1} ${x2 - dx},${y2} ${x2 - 4},${y2}`, mid: [(x1 + x2) / 2, (y1 + y2) / 2] };
  }
  // Backward wire: loop around underneath.
  const low = Math.max(a.y, b.y) + NODE_H + 40;
  return { d: `M${x1},${y1} C${x1 + 90},${y1} ${x1 + 90},${low} ${(x1 + x2) / 2},${low} S${x2 - 90},${y2} ${x2 - 4},${y2}`, mid: [(x1 + x2) / 2, low] };
}

function renderCanvas() {
  if (!S.design) return;
  const b = bounds();
  el.canvas.setAttribute('viewBox', `${b.minX} ${b.minY} ${b.w} ${b.h}`);
  const byId = Object.fromEntries(S.design.nodes.map(n => [n.id, n]));
  const roundEvents = S.events.filter(e => e.correlation === S.round);

  // Wires, with the latest packet of this round on each.
  let edges = '', packets = '';
  const inputNode = byId[S.design.input];
  if (inputNode) {
    const y = inputNode.y + NODE_H / 2;
    const last = roundEvents.find(e => e.kind === 'input');
    const got = roundEvents.find(e => e.kind === 'accepted' && e.from === 'input');
    edges += `<path class="dz-wire input ${got ? 'live' : ''}" d="M${inputNode.x - 64},${y} L${inputNode.x - 4},${y}" marker-end="url(#dz-arrow)"/>
      <text class="dz-in-label" x="${inputNode.x - 70}" y="${y - 22}">IN</text>`;
    if (last) packets += packet(inputNode.x - 62, y + 22, `${last.payload} · tick ${last.deliveryTick}`, got ? 'done' : 'fly');
  }
  for (const e of S.design.edges) {
    const a = byId[e.from], c = byId[e.to];
    if (!a || !c) continue;
    const { d, mid } = wirePath(a, c);
    mid[1] -= 18;   // ride just above the wire, clear of the arrow
    const onWire = roundEvents.filter(x => x.from === e.from && x.to === e.to);
    const queued = onWire.filter(x => x.kind === 'queued');
    const decided = onWire.filter(x => x.kind === 'accepted' || x.kind === 'rejected');
    const hl = S.highlight && S.highlight.from === e.from && S.highlight.to === e.to;
    const anyRejected = decided.some(x => x.kind === 'rejected');
    edges += `<path class="dz-wire ${queued.length ? 'live' : ''} ${hl ? 'hl' : ''} ${anyRejected ? 'rej' : ''}" d="${d}" marker-end="url(#dz-arrow)"><title>${esc(nameOf(e.from))} → ${esc(nameOf(e.to))}</title></path>`;
    if (queued.length) {
      const p = queued.at(-1);
      const flying = decided.length < queued.length;
      const label = `${p.payload} · tick ${p.deliveryTick}${queued.length > 1 ? ` · ×${queued.length}` : ''}${anyRejected ? ' · ✗' : ''}`;
      packets += packet(mid[0], mid[1], label, flying ? 'fly' : anyRejected && decided.every(x => x.kind === 'rejected') ? 'rej' : 'done');
    }
  }
  el.edges.innerHTML = edges;
  el.packets.innerHTML = packets;

  el.nodes.innerHTML = S.design.nodes.map(n => {
    const st = roundStatus(n.id);
    const sel = S.selected === n.id;
    const isInput = S.design.input === n.id;
    const lamp = n.display === 'lamp'
      ? `<circle class="dz-lamp ${st?.cls === 'on' ? 'on' : ''}" cx="${n.x + NODE_W - 22}" cy="${n.y + 24}" r="11"/>` : '';
    const hl = S.highlight === n.id;
    return `<g class="dz-node ${sel ? 'sel' : ''} ${hl ? 'hl' : ''} ${st?.cls ?? ''}" data-node="${esc(n.id)}" tabindex="0" role="button"
        aria-pressed="${sel}" aria-label="${esc(n.name)}${isInput ? ', receives input' : ''}. ${esc(st?.text ?? '')}">
      <rect x="${n.x}" y="${n.y}" width="${NODE_W}" height="${NODE_H}" rx="14"/>
      <text class="dz-name" x="${n.x + 14}" y="${n.y + 28}">${esc(n.name)}</text>
      <text class="dz-sub" x="${n.x + 14}" y="${n.y + 48}">${isInput ? 'input · ' : ''}${n.watch != null ? `watching RAM[${n.watch}]` : `${lineCount(n.source)} lines`}</text>
      <text class="dz-state" x="${n.x + 14}" y="${n.y + 70}">${esc(st?.text ?? '')}</text>
      ${lamp}
    </g>`;
  }).join('');
}

const lineCount = src => src.split('\n').filter(l => l.replace(/;.*/, '').trim()).length;
function packet(x, y, label, state) {
  const w = Math.max(54, label.length * 7.2 + 16);
  return `<g class="dz-packet ${state}" transform="translate(${x - w / 2},${y - 13})"><rect width="${w}" height="24" rx="12"/><text x="${w / 2}" y="16">${esc(label)}</text></g>`;
}

// ---- Side panel: the selected neuron's program and what it did -------------------------------

function renderSide() {
  const n = S.design?.nodes.find(x => x.id === S.selected);
  if (!n) {
    el.nodeH.textContent = 'Select a neuron';
    el.node.innerHTML = `<p class="muted">Select a neuron on the canvas (or Tab to it and press Enter) to read and edit its program.</p>${buildBanner()}`;
    return;
  }
  // Keep the editor element (and the caret) if it already shows this neuron.
  const existing = el.node.querySelector(`textarea[data-node="${CSS.escape(n.id)}"]`);
  el.nodeH.textContent = n.name;
  const state = S.snapshot?.nodes?.find(x => x.id === n.id);
  const errs = S.errors.filter(e => e.nodeId === n.id || e.nodeId == null);
  const st = roundStatus(n.id);
  const acts = S.events.filter(e => e.kind === 'activation' && e.from === n.id).slice(-6).reverse();
  const meta = `<p class="dz-node-meta">${S.design.input === n.id ? '<b>Receives the input.</b> ' : `<button type="button" class="text-btn" data-act="set-input">Set as input</button> · `}
    ${state ? `${state.bytes} / ${S.limits.maxProgramBytes} bytes · slot ${state.slot}` : 'not built yet'}${n.watch != null ? ` · watching RAM[${n.watch}]` : ''}</p>
    <p class="dz-node-state ${st?.cls ?? ''}">${esc(st?.text ?? '')}</p>`;
  const errorList = errs.length ? `<ul class="dz-errors" role="alert">${errs.map(e =>
    `<li>${e.line ? `<button type="button" class="text-btn" data-act="goto-line" data-line="${e.line}">Line ${e.line}</button>: ` : ''}${esc(e.message)}</li>`).join('')}</ul>` : '';
  const history = acts.length ? `<h3>Recent activations</h3><ul class="dz-acts">${acts.map(a =>
    `<li><button type="button" data-act="inspect" data-id="${a.activationId}" class="${S.inspected?.activationId === a.activationId ? 'on' : ''}">
      tick ${a.tick} · input ${a.payload} · ${a.fault ? '<b class="bad">fault</b>' : `${a.instructions} instructions`}</button></li>`).join('')}</ul>` : '';

  if (existing) {
    el.node.querySelector('.dz-meta-slot').innerHTML = meta;
    el.node.querySelector('.dz-err-slot').innerHTML = errorList;
    el.node.querySelector('.dz-build-slot').innerHTML = buildBanner();
    el.node.querySelector('.dz-hist-slot').innerHTML = history;
    markErrorLines(existing);
    return;
  }
  el.node.innerHTML = `
    <div class="dz-meta-slot">${meta}</div>
    <label class="dz-editor-label" for="dz-src">Program</label>
    <div class="dz-editor">
      <pre class="dz-gutter" aria-hidden="true"></pre>
      <textarea id="dz-src" data-node="${esc(n.id)}" spellcheck="false" autocapitalize="off" autocomplete="off" wrap="off"
        aria-describedby="dz-build">${esc(n.source)}</textarea>
    </div>
    <div class="dz-err-slot">${errorList}</div>
    <div class="dz-build-slot">${buildBanner()}</div>
    <details class="dz-ref"><summary>Instruction reference</summary>
      <table class="mini"><tbody>${S.reference.map(r => `<tr><th scope="row"><code>${r.mnemonic} ${esc(r.operands)}</code></th><td>${esc(r.meaning)}</td></tr>`).join('')}</tbody></table>
      <p class="muted small">Registers R0–R7 hold bytes and start at 0 each time a message arrives. RAM addresses are 0–255. Labels end with a colon; comments start with a semicolon.</p>
    </details>
    <div class="dz-hist-slot">${history}</div>`;
  const ta = el.node.querySelector('textarea');
  ta.addEventListener('input', () => {
    n.source = ta.value;
    updateGutter(ta);
    renderRun();
    el.node.querySelector('.dz-build-slot').innerHTML = buildBanner();
  });
  ta.addEventListener('scroll', () => { el.node.querySelector('.dz-gutter').scrollTop = ta.scrollTop; });
  ta.addEventListener('keydown', e => {
    if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') { e.preventDefault(); rebuild(); }
  });
  updateGutter(ta);
}

function updateGutter(ta) {
  const g = el.node.querySelector('.dz-gutter');
  const count = ta.value.split('\n').length;
  g.innerHTML = Array.from({ length: count }, (_, i) => `<span data-line="${i + 1}">${i + 1}</span>`).join('\n');
  markErrorLines(ta);
}
function markErrorLines(ta) {
  const lines = new Set(S.errors.filter(e => e.nodeId === ta.dataset.node && e.line).map(e => e.line));
  for (const s of el.node.querySelectorAll('.dz-gutter span')) s.classList.toggle('err', lines.has(Number(s.dataset.line)));
}

function buildBanner() {
  if (!S.design) return '';
  const isDirty = dirty();
  const failed = S.errors.length > 0;
  let cls = 'ok', text = S.buildNote || 'Built.';
  if (failed) { cls = 'bad'; text = S.buildCode === 'slots' ? S.errors[0].message : 'The last build failed. The machine still runs the previous version.'; }
  else if (isDirty) { cls = 'warn'; text = 'Edited. Rebuild to run this version.'; }
  return `<div class="dz-build ${cls}" id="dz-build"><span>${esc(text)}</span>
    <button type="button" class="${isDirty || failed ? 'primary' : ''}" data-act="rebuild" ${(S.snapshot?.pending ?? 0) > 0 ? 'disabled title="Messages are still traveling"' : ''}>Rebuild</button>
    ${S.buildCode === 'slots' ? '<button type="button" data-act="fresh-build">Fresh build</button>' : ''}</div>`;
}

function rebuild(fresh = false) {
  if ((S.snapshot?.pending ?? 0) > 0) { say('Messages are still traveling. Finish the round first.'); return; }
  const ok = applyDesign(fresh);
  say(ok ? (fresh ? 'Fresh build ready. Memory is empty.' : 'Rebuilt. Memory kept.') : 'Build failed. Nothing changed in the machine.');
  render();
  if (!ok) {
    const first = S.errors.find(e => e.nodeId);
    if (first && first.nodeId !== S.selected) { S.selected = first.nodeId; render(); }
  }
}

// ---- Timeline --------------------------------------------------------------------------------

function renderTimeline() {
  if (!S.events.length) { el.timeline.innerHTML = `<li class="muted">Nothing has happened yet.</li>`; return; }
  el.timeline.innerHTML = S.events.map((e, i) => {
    let what;
    switch (e.kind) {
      case 'input': what = `Input → ${esc(nameOf(e.to))}: ${e.payload} <span class="muted">(arrives tick ${e.deliveryTick})</span>`; break;
      case 'queued': what = `${esc(nameOf(e.from))} → ${esc(nameOf(e.to))}: ${e.payload} <span class="muted">queued for tick ${e.deliveryTick}</span>`; break;
      case 'accepted': what = `${esc(nameOf(e.from))} → ${esc(nameOf(e.to))}: ${e.payload} <b class="good">delivered</b>`; break;
      case 'rejected': what = `${esc(nameOf(e.from))} → ${esc(nameOf(e.to))}: ${e.payload} <b class="bad">rejected</b> <span class="muted">${esc(e.reason)}</span>`; break;
      case 'activation': what = `${esc(nameOf(e.from))} ran on ${e.payload}: ${e.fault ? `<b class="bad">fault · ${esc(e.fault)}</b>` : `${e.instructions} instructions`}`; break;
      default: what = esc(e.kind);
    }
    const sel = S.inspected?.activationId != null && e.activationId === S.inspected.activationId;
    return `<li class="${e.kind} ${sel ? 'on' : ''}"><button type="button" data-act="event" data-i="${i}">
      <span class="t">t${e.tick}</span><span class="w">${what}</span></button></li>`;
  }).join('');
  el.timeline.scrollTop = el.timeline.scrollHeight;
}

// ---- Inspector -------------------------------------------------------------------------------

let player = null;
function inspect(activationId, { pos = 0, why = null } = {}) {
  const r = S.engine.trace(activationId);
  if (!r.ok || !r.trace) { el.insMeta.textContent = r.message ?? 'That recording is not available.'; return; }
  const ct = r.trace;
  const t = ct.trace;
  S.inspected = { activationId, trace: ct };
  const cells = S.built?.nodes.find(n => n.id === ct.nodeId)?.cells ?? {};
  player ??= createTracePlayer(el.player, {
    arrival: tr => `Message ${tr.input} arrives. RAM is whatever this neuron kept from earlier messages; registers start at zero.`,
    cellTitle: i => `RAM[${i}]`,
  });
  el.player.hidden = false;
  player.load(t, ct.lines, { pos });
  const status = {
    verified: '<span class="ok">✓ replay matches the machine</span>',
    faulted: '<span class="bad">Faulted</span> · the recorded writes agree with the machine\'s RAM',
    'faulted-inconsistent': '<span class="bad">Faulted</span> · the recording does not reproduce the machine\'s RAM',
    inconsistent: '<span class="bad">Not verified</span> · the replay does not reproduce the machine',
    interrupted: '<span class="bad">Incomplete recording</span>',
  }[t.status] ?? esc(t.status);
  const named = Object.keys(cells).length ? ` · named cells: ${Object.entries(cells).map(([k, v]) => `RAM[${k}] ${esc(v)}`).join(', ')}` : '';
  el.insMeta.innerHTML = `<b>${esc(ct.nodeName)}</b> · replay of tick ${t.tick} · input ${t.input} · ${t.steps.length} instructions · revision ${ct.revision}${ct.revision !== S.snapshot?.revision ? ' (older code)' : ''} · ${status}
    ${t.fault ? `<br><span class="bad">Fault: ${esc(t.fault)}</span>` : ''}${ct.sourceMapVerified ? '' : '<br><span class="muted">Source lines unavailable for this program; showing byte addresses.</span>'}
    <br><span class="muted">Replay cursor, separate from the live clock (tick ${S.snapshot?.tick ?? 0}).${named}</span>`;
  el.why.hidden = !why;
  if (why) el.why.innerHTML = why;
  render();
}

// "See why": the recorded comparison in Threshold's latest activation, and the SEND that followed.
function seeWhy() {
  const act = S.events.filter(e => e.kind === 'activation' && e.from === 'threshold').at(-1);
  if (!act) return;
  const r = S.engine.trace(act.activationId);
  const t = r.ok && r.trace?.trace;
  if (!t) return;
  const gi = t.steps.findIndex(s => s.text.startsWith('GT '));
  if (gi < 0) { inspect(act.activationId); return; }
  const g = t.steps[gi];
  const [, d, a, b] = /^GT R(\d) R(\d) R(\d)/.exec(g.text).map(Number);
  const left = g.registers[a], right = g.registers[b], result = g.registersAfter?.[d];
  if (result == null) { inspect(act.activationId, { pos: gi + 1 }); return; }
  const send = t.steps.slice(gi).find(s => s.text.startsWith('SEND'));
  const sent = send ? send.registers[Number(/R(\d)/.exec(send.text)[1])] : null;
  const why = `<b>${left} ${result ? 'exceeds' : 'does not exceed'} ${right}</b>, so <code>${g.text}</code> put ${result} in R${d}${send ? `, and <code>${send.text}</code> sent ${sent} to the lamp` : ''}.`;
  inspect(act.activationId, { pos: gi + 1, why });
  S.selected = 'threshold';
  render();
  document.querySelector('.dz-inspect').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
}

// ---- Examples --------------------------------------------------------------------------------

async function loadExample(key, { confirmFirst = true } = {}) {
  const ex = S.examples.find(e => e.example.key === key);
  if (!ex) return;
  if (confirmFirst && S.design && edited() && !await confirm('Replace your circuit?', 'Your edits to this circuit are not saved anywhere. Loading another example replaces them.', 'Replace')) {
    el.example.value = S.exampleKey;
    return;
  }
  stopTimer();
  S.design = clone(ex);
  S.pristine = clone(ex);
  S.exampleKey = key;
  S.offWith7 = false;
  S.selected = null;
  S.highlight = null;
  el.player.hidden = true; el.why.hidden = true;
  el.insMeta.textContent = 'Send a byte, then select a neuron\'s activation to replay it, instruction by instruction.';
  el.hint.hidden = true;
  el.example.value = key;
  applyDesign(true);
  el.question.innerHTML = `${esc(ex.example.question)}${ex.example.inputHelp ? `<span class="dz-help">${esc(ex.example.inputHelp)}</span>` : ''}${ex.example.note ? `<span class="dz-note">${esc(ex.example.note)}</span>` : ''}`;
  el.input.value = ex.example.suggestedInputs[0] ?? 0;
  el.suggest.innerHTML = `<span class="muted small">Try</span> ` + ex.example.suggestedInputs.map(v => `<button type="button" class="chip" data-act="suggest" data-v="${v}">${v}</button>`).join('');
  say('');
  render();
}
const edited = () => JSON.stringify(S.design) !== JSON.stringify(S.pristine);

function confirm(title, text, ok) {
  return new Promise(resolve => {
    $('dz-confirm-title').textContent = title;
    $('dz-confirm-text').textContent = text;
    $('dz-confirm-ok').textContent = ok;
    el.dialog.returnValue = '';
    el.dialog.showModal();
    el.dialog.addEventListener('close', () => resolve(el.dialog.returnValue === 'ok'), { once: true });
  });
}

// ---- Events ----------------------------------------------------------------------------------

el.send.addEventListener('click', sendByte);
el.input.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); sendByte(); } });
el.step.addEventListener('click', () => { S.playing = false; stopTimer(); stepTick(); render(); });
el.play.addEventListener('click', () => { S.playing = !(S.playing && S.timer); if (S.playing) { stepTick(); schedule(); } else stopTimer(); render(); });
el.reset.addEventListener('click', () => {
  stopTimer();
  const design = S.design;
  S.design = clone(S.built);   // reset the machine for the built design; keep unbuilt edits in the editor
  applyDesign(true);
  S.design = design;
  S.playing = true;
  el.player.hidden = true; el.why.hidden = true; el.hint.hidden = true;
  el.insMeta.textContent = 'Execution reset. RAM, queue, clock and timeline are empty; the design is unchanged.';
  say('Execution reset. Memory is empty.');
  render();
});
el.example.addEventListener('change', () => loadExample(el.example.value));

el.canvas.addEventListener('click', e => {
  const g = e.target.closest('[data-node]');
  if (g) { S.selected = g.dataset.node; S.highlight = null; render(); }
});
el.canvas.addEventListener('keydown', e => {
  const g = e.target.closest('[data-node]');
  if (g && (e.key === 'Enter' || e.key === ' ')) {
    e.preventDefault();
    S.selected = g.dataset.node; render();
    el.node.querySelector('textarea')?.focus();
  }
});

document.addEventListener('click', e => {
  const b = e.target.closest('[data-act]');
  if (!b) return;
  const act = b.dataset.act;
  if (act === 'rebuild') rebuild(false);
  else if (act === 'fresh-build') rebuild(true);
  else if (act === 'suggest') { el.input.value = b.dataset.v; if (!el.send.disabled) sendByte(); }
  else if (act === 'set-input') setInput(S.selected);
  else if (act === 'inspect') inspect(Number(b.dataset.id));
  else if (act === 'goto-line') gotoLine(Number(b.dataset.line));
  else if (act === 'show-hint') { S.selected = 'threshold'; render(); gotoLine(2, 'CONST R1 7'); }
  else if (act === 'see-why') seeWhy();
  else if (act === 'focus-example') { el.example.focus(); el.example.scrollIntoView({ block: 'center' }); }
  else if (act === 'event') {
    const ev = S.events[Number(b.dataset.i)];
    if (!ev) return;
    if (ev.kind === 'activation') { S.selected = ev.from; S.highlight = ev.from; inspect(ev.activationId); }
    else if (ev.kind === 'accepted' || ev.kind === 'rejected' || ev.kind === 'queued') {
      S.highlight = ev.from === 'input' ? ev.to : { from: ev.from, to: ev.to };
      const run = ev.kind === 'accepted' && S.events.slice(Number(b.dataset.i)).find(x => x.kind === 'activation' && x.from === ev.to);
      if (run) { S.selected = ev.to; inspect(run.activationId); } else render();
    } else { S.highlight = ev.to; render(); }
  }
});

function gotoLine(line, select) {
  const ta = el.node.querySelector('textarea');
  if (!ta) return;
  const lines = ta.value.split('\n');
  const start = lines.slice(0, line - 1).reduce((s, l) => s + l.length + 1, 0);
  const text = lines[line - 1] ?? '';
  let from = start, to = start + text.length;
  if (select) { const k = text.indexOf(select.split(' ').at(-1), text.indexOf(select.split(' ')[0])); if (k >= 0) { from = start + text.lastIndexOf(select.split(' ').at(-1)); to = from + select.split(' ').at(-1).length; } }
  ta.focus();
  ta.setSelectionRange(from, to);
}

window.addEventListener('beforeunload', e => { if (S.design && edited()) { e.preventDefault(); e.returnValue = ''; } });

// ---- Boot ------------------------------------------------------------------------------------

async function boot() {
  try {
    S.engine = await startCircuitEngine();
    const ex = S.engine.examples;
    S.examples = ex.examples; S.reference = ex.reference; S.limits = ex.limits;
    el.example.innerHTML = S.examples.map(e => `<option value="${esc(e.example.key)}">${esc(e.title)}</option>`).join('');
    el.status.textContent = 'Live machine';
    el.status.classList.add('live');
    el.status.title = 'The Anam virtual machine, compiled to WebAssembly, running in your browser';
    await loadExample('threshold', { confirmFirst: false });
  } catch (error) {
    el.status.textContent = 'Machine unavailable';
    el.status.classList.add('failed');
    el.question.textContent = `The virtual machine couldn't start in this browser (${error.message || error}). Nothing can run without it.`;
    el.send.disabled = el.step.disabled = el.play.disabled = el.reset.disabled = true;
  }
}
boot();
