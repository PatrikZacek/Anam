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
  exampleKey: null, pristine: null,   // the design as last loaded or saved, to warn before losing edits
  machineIds: new Set(),              // every id this machine has run since its fresh build; new neurons never reuse one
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
  selectedEdge: null,    // { from, to } chosen on the canvas
  view: null,            // the canvas viewBox { x, y, w, h }; null means fit
  undo: [], redo: [],    // design snapshots; the input target is a machine setting and is not part of them
  typing: null,          // the design before the current burst of typing in the editor
};
const MAX_HISTORY = 100;

// ---- Engine ----------------------------------------------------------------------------------

function snapshotFrom(r) { if (r?.snapshot) S.snapshot = r.snapshot; }

function applyDesign(fresh) {
  const r = S.engine.apply(S.design, fresh);
  if (!r.ok) { S.errors = [{ message: r.message }]; return false; }
  snapshotFrom(r);
  if (!r.build.ok) { S.errors = r.build.errors; S.buildCode = r.build.code; return false; }
  S.errors = []; S.buildCode = null;
  S.built = clone(S.design);
  if (r.build.mode === 'fresh') S.machineIds.clear();
  for (const n of S.design.nodes) S.machineIds.add(n.id);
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

// ---- Editing ---------------------------------------------------------------------------------
// Every change to the design goes through edit(): one undo step, then the page redraws. Programs and wires take
// effect only when the visitor rebuilds. Names, positions and watched cells take effect at once: C# copies them onto
// the running revision without touching the machine (Present).

function edit(mutate, { snapshot = clone(S.design) } = {}) {
  S.undo.push(snapshot);
  if (S.undo.length > MAX_HISTORY) S.undo.shift();
  S.redo = [];
  mutate(S.design);
  afterEdit();
}

function restore(from, to) {
  if (!from.length) return;
  to.push(clone(S.design));
  S.design = from.pop();
  // The input target lives on the machine, not in the edit history: follow the running machine's target when the
  // restored design has that neuron, and otherwise show no input until the visitor picks one. A snapshot's input
  // would otherwise be replayed and point the Send button at a neuron the machine does not send to.
  const live = S.built ? S.snapshot?.input ?? null : S.design.input;
  S.design.input = live != null && S.design.nodes.some(n => n.id === live) ? live : null;
  afterEdit();
}

// True when the page and the running machine name the same input neuron. Sending is allowed only then.
const inputInSync = () => !S.built || (S.snapshot?.input ?? null) === (S.design.input ?? null);

function afterEdit() {
  if (!S.design.nodes.some(n => n.id === S.selected)) S.selected = null;
  if (S.selectedEdge && !S.design.edges.some(e => e.from === S.selectedEdge.from && e.to === S.selectedEdge.to)) S.selectedEdge = null;
  present();
  render();
}

// Copy presentation fields onto the running revision (C#) and onto our copy of it, never programs or wires.
function present() {
  if (!S.engine || !S.built) return;
  const r = S.engine.present(S.design);
  if (r.ok && r.presented) {
    snapshotFrom(r);
    for (const b of S.built.nodes) {
      const d = S.design.nodes.find(n => n.id === b.id);
      if (d) Object.assign(b, { name: d.name, x: d.x, y: d.y, watch: d.watch, display: d.display, cells: d.cells });
    }
    S.built.title = S.design.title;
  }
}

const freeId = base => {
  const stem = base.replace(/[^a-z0-9-]/gi, '').toLowerCase().slice(0, 30) || 'neuron';
  for (let k = 1; ; k++) { const id = k === 1 && stem !== 'neuron' ? stem : `${stem}-${k}`; if (!S.design.nodes.some(n => n.id === id) && !S.machineIds.has(id)) return id; }
};

// First spot at or after (x, y) that overlaps no other neuron: try below, then further right.
function freeSpot(x, y) {
  const clear = (px, py) => S.design.nodes.every(n =>
    px + NODE_W + 20 <= n.x || n.x + NODE_W + 20 <= px || py + NODE_H + 20 <= n.y || n.y + NODE_H + 20 <= py);
  for (let col = 0; col < 8; col++)
    for (let row = 0; row < 8; row++) {
      const px = snap(x + col * (NODE_W + 40)), py = snap(y + row * (NODE_H + 30));
      if (clear(px, py)) return { x: px, y: py };
    }
  return { x: snap(x), y: snap(y) };
}

// Refit when a new neuron landed outside the visible part of the canvas.
function showNode(id) {
  const n = S.design.nodes.find(x => x.id === id), v = S.view;
  if (n && v && (n.x < v.x || n.y < v.y || n.x + NODE_W > v.x + v.w || n.y + NODE_H > v.y + v.h)) fit();
}

function addNode() {
  if (S.design.nodes.length >= S.limits.maxNodes) { say(`A circuit can have at most ${S.limits.maxNodes} neurons.`); return; }
  const v = S.view ?? fitView();
  const k = S.design.nodes.length + 1;
  const id = freeId('neuron');
  const at = freeSpot(v.x + v.w / 2 - NODE_W / 2, v.y + v.h / 2 - NODE_H / 2);
  edit(d => d.nodes.push({ id, name: `Neuron ${id.split('-').at(-1) ?? k}`, source: 'READ R0\nSEND R0\nHALT\n',
    x: at.x, y: at.y, watch: null, display: 'none', cells: null }));
  chooseNode(id);
  showNode(id);
  say(`Added ${nameOf(id)}. It is not built yet: wire it, then Rebuild.`);
  render();
}

function duplicateNode(id = S.selected) {
  const n = S.design.nodes.find(x => x.id === id);
  if (!n) { say('Select a neuron to duplicate.'); return; }
  if (S.design.nodes.length >= S.limits.maxNodes) { say(`A circuit can have at most ${S.limits.maxNodes} neurons.`); return; }
  const copyId = freeId(`${n.id}-copy`);
  const at = freeSpot(n.x + 30, n.y + NODE_H + 30);
  edit(d => d.nodes.push({ ...clone(n), id: copyId, name: `${n.name} copy`.slice(0, 40), x: at.x, y: at.y }));
  chooseNode(copyId);
  showNode(copyId);
  say(`Duplicated ${n.name}. The copy has its own program and will start with empty memory. It has no wires yet.`);
  render();
}

function deleteSelected() {
  if (S.selectedEdge) { removeEdge(S.selectedEdge.from, S.selectedEdge.to); return; }
  const n = S.design.nodes.find(x => x.id === S.selected);
  if (!n) { say('Select a neuron or a wire to delete.'); return; }
  if (S.design.nodes.length === 1) { say('A circuit needs at least one neuron.'); return; }
  edit(d => {
    d.nodes = d.nodes.filter(x => x.id !== n.id);
    d.edges = d.edges.filter(e => e.from !== n.id && e.to !== n.id);
    if (d.input === n.id) d.input = null;
  });
  say(`Deleted ${n.name}. Rebuild to apply; its memory is never given to another neuron.`);
}

function addEdge(from, to) {
  if (!from || !to || from === to || S.design.edges.some(e => e.from === from && e.to === to)) return;
  edit(d => d.edges.push({ from, to }));
  say(`Wired ${nameOf(from)} → ${nameOf(to)}. Rebuild to apply.`);
}

function removeEdge(from, to) {
  edit(d => { d.edges = d.edges.filter(e => !(e.from === from && e.to === to)); });
  S.selectedEdge = null;
  say(`Removed the wire ${nameOf(from)} → ${nameOf(to)}. Rebuild to apply.`);
  render();
}

const snap = v => Math.round(v / 10) * 10;

function sendByte() {
  if (S.busy || !S.engine) return;
  // Read the raw text: Number('') is 0, and a blank field must never send a real zero byte.
  const raw = el.input.value.trim();
  const v = /^\d{1,3}$/.test(raw) ? Number(raw) : NaN;
  if (!(v >= 0 && v <= 255)) { say('Type a whole number from 0 to 255.'); el.input.focus(); return; }
  if (dirty()) { say('Rebuild first: the machine is still running the previous version of your edits.'); return; }
  if (!inputInSync() || !S.design.input) { say('Choose which neuron receives the input: select it and press Set as input.'); render(); return; }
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
  // The program as shipped, from the examples themselves: saving or opening a file never changes what the tutorial
  // treats as the original threshold.
  const shipped = S.examples.find(e => e.example.key === 'threshold')?.nodes.find(n => n.id === 'threshold')?.source;
  const running = S.built?.nodes.find(n => n.id === 'threshold')?.source;
  const original = running === shipped;
  const on = lamp.value !== 0;
  if (!on && input === 7 && original) S.offWith7 = true;
  el.hint.hidden = false;
  el.hint.className = 'dz-hint';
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
  if (!state) return { text: 'Not built yet', cls: 'idle', delivered: false, value: null };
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
  // The button names the neuron the machine will actually send to; on any disagreement it names none.
  const inputName = S.design?.input && inputInSync() ? nameOf(S.design.input) : null;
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
  const tool = a => document.querySelector(`.dz-tools [data-act="${a}"]`);
  tool('undo').disabled = !S.undo.length;
  tool('redo').disabled = !S.redo.length;
  tool('duplicate').disabled = !S.selected || S.design.nodes.length >= (S.limits?.maxNodes ?? 8);
  tool('add-node').disabled = !S.design || S.design.nodes.length >= (S.limits?.maxNodes ?? 8);
  tool('delete').disabled = !S.selectedEdge && (!S.selected || S.design.nodes.length < 2);
}

// ---- View: pan and zoom over a viewBox that keeps the canvas's own aspect ratio ------------------

function bounds() {
  const ns = S.design.nodes;
  const minX = Math.min(...ns.map(n => n.x)) - 125, minY = Math.min(...ns.map(n => n.y)) - 50;
  const maxX = Math.max(...ns.map(n => n.x)) + NODE_W + 40, maxY = Math.max(...ns.map(n => n.y)) + NODE_H + 60;
  return { minX, minY, w: maxX - minX, h: maxY - minY };
}

const aspect = () => (el.canvas.clientWidth || 600) / (el.canvas.clientHeight || 360);
// The whole circuit, centered. With readable, a narrow canvas never shrinks neurons below about half
// size: the view starts at the circuit's left edge and the rest is a pan away.
function fitView(readable = S.autoFit === 'readable') {
  const b = bounds(), a = aspect();
  let w = Math.max(b.w, 420), h = Math.max(b.h, 260);
  if (w / h < a) w = h * a; else h = w / a;
  const maxW = (el.canvas.clientWidth || 600) / 0.5;
  if (readable && w > maxW) { w = maxW; h = w / a; return { x: b.minX, y: b.minY + b.h / 2 - h / 2, w, h }; }
  return { x: b.minX + b.w / 2 - w / 2, y: b.minY + b.h / 2 - h / 2, w, h };
}
// fit('readable') is the automatic view after loading; the Fit button and F always show everything.
function fit(mode = 'whole') { S.autoFit = mode; S.view = fitView(); renderCanvas(); }
function zoom(factor, cx, cy) {
  const v = S.view ?? fitView();
  S.autoFit = false;
  const w = Math.min(4000, Math.max(240, v.w * factor));
  const k = w / v.w;
  cx ??= v.x + v.w / 2; cy ??= v.y + v.h / 2;
  S.view = { x: cx - (cx - v.x) * k, y: cy - (cy - v.y) * k, w, h: v.h * k };
  renderCanvas();
}
// Screen point → canvas units.
function toCanvas(clientX, clientY) {
  const p = el.canvas.createSVGPoint();
  p.x = clientX; p.y = clientY;
  return p.matrixTransform(el.canvas.getScreenCTM().inverse());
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
  S.view ??= fitView();
  // Keep the canvas's aspect if its size changed (rotation, resize).
  const a = aspect();
  if (Math.abs(S.view.w / S.view.h - a) > 0.01) S.view = { ...S.view, h: S.view.w / a };
  el.canvas.setAttribute('viewBox', `${S.view.x} ${S.view.y} ${S.view.w} ${S.view.h}`);
  const byId = Object.fromEntries(S.design.nodes.map(n => [n.id, n]));
  const builtEdge = e => S.built?.edges.some(b => b.from === e.from && b.to === e.to);
  const built = id => S.snapshot?.nodes?.some(n => n.id === id);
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
    const sel = S.selectedEdge && S.selectedEdge.from === e.from && S.selectedEdge.to === e.to;
    const draft = !builtEdge(e);
    edges += `<path class="dz-wire ${queued.length ? 'live' : ''} ${hl || sel ? 'hl' : ''} ${anyRejected ? 'rej' : ''} ${draft ? 'draft' : ''}" d="${d}" marker-end="url(#dz-arrow)"/>
      <path class="dz-wire-hit" d="${d}" data-edge-from="${esc(e.from)}" data-edge-to="${esc(e.to)}" tabindex="0" role="button"
        aria-label="Wire ${esc(nameOf(e.from))} to ${esc(nameOf(e.to))}${draft ? ', not built yet' : ''}"><title>${esc(nameOf(e.from))} → ${esc(nameOf(e.to))}${draft ? ' (not built yet)' : ''}</title></path>`;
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
    return `<g class="dz-node ${sel ? 'sel' : ''} ${hl ? 'hl' : ''} ${st?.cls ?? ''} ${built(n.id) ? '' : 'draft'}" data-node="${esc(n.id)}" tabindex="0" role="button"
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

// Text fields that edit the design: live while typing, one undo step per visit to the field.
function bindField(input, apply, { live = true } = {}) {
  let before = null;
  input.addEventListener('focus', () => { before = clone(S.design); });
  if (live) input.addEventListener('input', () => { if (apply(S.design, input.value) !== false) { renderCanvas(); renderRun(); } });
  input.addEventListener('change', () => {
    const prior = before ?? (live ? null : clone(S.design));
    if (!live && apply(S.design, input.value) === false) return;
    if (prior && JSON.stringify(prior) !== JSON.stringify(S.design)) edit(() => {}, { snapshot: prior });
    else afterEdit();
    before = clone(S.design);
  });
}
// Re-render must not fight the visitor: only refresh a field's value when it is not being edited.
function syncField(sel, value) {
  const f = el.node.querySelector(sel);
  if (f && document.activeElement !== f && f.value !== String(value ?? '')) f.value = value ?? '';
}

const RULE = 'Each wire can deliver one message per input. Send another input to start a new round.';

function renderSide() {
  const n = S.design?.nodes.find(x => x.id === S.selected);
  if (!n) { renderSideCircuit(); return; }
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
  const wires = wiresPanel(n);

  if (existing) {
    el.node.querySelector('.dz-meta-slot').innerHTML = meta;
    el.node.querySelector('.dz-err-slot').innerHTML = errorList;
    el.node.querySelector('.dz-build-slot').innerHTML = buildBanner();
    el.node.querySelector('.dz-wire-slot').innerHTML = wires;
    el.node.querySelector('.dz-hist-slot').innerHTML = history;
    syncField('#dz-name', n.name);
    syncField('#dz-watch', n.watch);
    syncField('#dz-display', n.display);
    if (document.activeElement !== existing && existing.value !== n.source) { existing.value = n.source; updateGutter(existing); }
    markErrorLines(existing);
    return;
  }
  el.node.innerHTML = `
    <div class="dz-meta-slot">${meta}</div>
    <div class="dz-props">
      <label>Name <input id="dz-name" maxlength="40" value="${esc(n.name)}" autocomplete="off"></label>
      <label>Watch RAM cell <input id="dz-watch" type="number" min="0" max="255" inputmode="numeric" placeholder="none" value="${n.watch ?? ''}"></label>
      <label>Show as <select id="dz-display">
        <option value="none">text only</option><option value="lamp">a lamp</option><option value="number">a number</option></select></label>
    </div>
    <label class="dz-editor-label" for="dz-src">Program</label>
    <div class="dz-editor">
      <pre class="dz-gutter" aria-hidden="true"></pre>
      <textarea id="dz-src" data-node="${esc(n.id)}" spellcheck="false" autocapitalize="off" autocomplete="off" wrap="off"
        aria-describedby="dz-build">${esc(n.source)}</textarea>
    </div>
    <div class="dz-err-slot">${errorList}</div>
    <div class="dz-build-slot">${buildBanner()}</div>
    <div class="dz-wire-slot">${wires}</div>
    <details class="dz-ref"><summary>Instruction reference</summary>
      <table class="mini"><tbody>${S.reference.map(r => `<tr><th scope="row"><code>${r.mnemonic} ${esc(r.operands)}</code></th><td>${esc(r.meaning)}</td></tr>`).join('')}</tbody></table>
      <p class="muted small">Registers R0–R7 hold bytes and start at 0 each time a message arrives. RAM addresses are 0–255. Labels end with a colon; comments start with a semicolon. SEND goes out on every wire leaving this neuron. ${RULE}</p>
    </details>
    <div class="dz-hist-slot">${history}</div>`;
  el.node.querySelector('#dz-display').value = n.display;
  const node = () => S.design.nodes.find(x => x.id === n.id);
  bindField(el.node.querySelector('#dz-name'), (d, v) => {
    const t = v.trim();
    if (!t) return false;
    node().name = t.slice(0, 40);
    el.nodeH.textContent = node().name;
  });
  bindField(el.node.querySelector('#dz-watch'), (d, v) => {
    const f = el.node.querySelector('#dz-watch');
    const w = v.trim() === '' ? null : /^\d{1,3}$/.test(v.trim()) && Number(v) <= 255 ? Number(v) : NaN;
    f.setAttribute('aria-invalid', String(Number.isNaN(w)));
    if (Number.isNaN(w)) return false;
    node().watch = w;
    if (w == null) node().display = 'none';
  });
  bindField(el.node.querySelector('#dz-display'), (d, v) => {
    node().display = v;
    if (v !== 'none' && node().watch == null) node().watch = 0;
  }, { live: false });
  const ta = el.node.querySelector('textarea');
  ta.addEventListener('focus', () => { S.typing = clone(S.design); });
  ta.addEventListener('input', () => {
    if (S.typing) { S.undo.push(S.typing); if (S.undo.length > MAX_HISTORY) S.undo.shift(); S.redo = []; S.typing = null; }
    node().source = ta.value;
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

function wiresPanel(n) {
  const out = S.design.edges.filter(e => e.from === n.id);
  const inc = S.design.edges.filter(e => e.to === n.id);
  const targets = S.design.nodes.filter(x => x.id !== n.id && !out.some(e => e.to === x.id));
  const row = (e, label) => `<li><button type="button" class="text-btn" data-act="select-edge" data-from="${esc(e.from)}" data-to="${esc(e.to)}">${label}</button>
    <button type="button" class="small" data-act="remove-edge" data-from="${esc(e.from)}" data-to="${esc(e.to)}" aria-label="Remove the wire ${esc(nameOf(e.from))} to ${esc(nameOf(e.to))}">Remove</button></li>`;
  return `<h3>Wires</h3>
    <ul class="dz-wires">
      ${out.map(e => row(e, `→ ${esc(nameOf(e.to))}`)).join('')}
      ${inc.map(e => row(e, `${esc(nameOf(e.from))} →`)).join('')}
      ${out.length + inc.length ? '' : '<li class="muted">No wires yet.</li>'}
    </ul>
    ${targets.length ? `<div class="dz-connect"><label>Send to <select id="dz-connect-to">${targets.map(t => `<option value="${esc(t.id)}">${esc(t.name)}</option>`).join('')}</select></label>
      <button type="button" data-act="connect">Connect</button></div>` : ''}`;
}

function renderSideCircuit() {
  const e = S.selectedEdge;
  if (e) {
    const built = S.built?.edges.some(b => b.from === e.from && b.to === e.to);
    el.nodeH.textContent = `Wire: ${nameOf(e.from)} → ${nameOf(e.to)}`;
    el.node.innerHTML = `<p>${built ? 'Part of the running circuit.' : '<b>Not built yet.</b> Rebuild to apply it.'}</p>
      <p class="dz-rule">${RULE}</p>
      <p class="muted small">A zero is a real message. Two different neurons may each reach the same receiver in one round.</p>
      <div class="row"><button type="button" data-act="remove-edge" data-from="${esc(e.from)}" data-to="${esc(e.to)}">Remove wire</button>
        <button type="button" data-act="select" data-id="${esc(e.from)}">Select ${esc(nameOf(e.from))}</button>
        <button type="button" data-act="select" data-id="${esc(e.to)}">Select ${esc(nameOf(e.to))}</button></div>
      ${buildBanner()}`;
    return;
  }
  el.nodeH.textContent = 'Circuit';
  if (!el.node.querySelector('#dz-title-input')) {
    el.node.innerHTML = `<label class="dz-props">Circuit name <input id="dz-title-input" maxlength="80" autocomplete="off"></label>
      <div class="dz-circuit-info"></div>`;
    bindField(el.node.querySelector('#dz-title-input'), (d, v) => { if (!v.trim()) return false; d.title = v.trim().slice(0, 80); });
  }
  syncField('#dz-title-input', S.design?.title);
  const nodes = S.design?.nodes.length ?? 0;
  el.node.querySelector('.dz-circuit-info').innerHTML = `
    <p class="muted">${nodes} of ${S.limits?.maxNodes ?? 8} neurons · ${S.design?.edges.length ?? 0} wires. Select a neuron on the canvas (or Tab to it and press Enter) to read and edit its program, or a wire to remove it.</p>
    ${buildBanner()}`;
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
  if (failed) { cls = 'bad'; text = S.buildCode === 'slots' ? 'This change needs a clean slot, and none is left. The machine still runs the previous version; a fresh build runs your design with empty memory.' : 'The last build failed. The machine still runs the previous version.'; }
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
    if (first && first.nodeId !== S.selected) { chooseNode(first.nodeId); render(); }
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
  chooseNode('threshold');
  render();
  document.querySelector('.dz-inspect').scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'start' });
}

// ---- Examples --------------------------------------------------------------------------------

const BLANK = () => ({
  version: 1, title: 'My circuit', input: 'neuron-1', example: null, edges: [],
  nodes: [{ id: 'neuron-1', name: 'Neuron 1', source: '; Runs once for every message that arrives.\nREAD R0      ; R0 = the byte that arrived\nSEND R0      ; pass it on along every wire\nHALT\n', x: 80, y: 160, watch: null, display: 'none', cells: null }],
});

async function loadExample(key, { confirmFirst = true } = {}) {
  if (key === '__custom') return;
  const ex = key === '__blank' ? BLANK() : S.examples.find(e => e.example.key === key);
  if (!ex) return;
  if (confirmFirst && S.design && edited() && !await confirm('Replace your circuit?', 'Your edits to this circuit are not saved. Export them first if you want to keep them. Loading another circuit replaces them.', 'Replace')) {
    syncPicker();
    return;
  }
  loadDesign(ex, key === '__blank' ? null : key);
  if (key === '__blank') say('A blank circuit with one neuron. Add neurons, wire them in the panel, then Rebuild.');
}

// Replace the working design and build a fresh machine for it. Never sends anything.
function loadDesign(design, exampleKey) {
  stopTimer();
  S.design = clone(design);
  S.pristine = clone(design);
  S.exampleKey = exampleKey;
  S.offWith7 = false;
  S.selected = null; S.selectedEdge = null; S.highlight = null;
  S.undo = []; S.redo = []; S.view = null;
  S.playing = true;
  el.player.hidden = true; el.why.hidden = true;
  el.insMeta.textContent = 'Send a byte, then select a neuron\'s activation to replay it, instruction by instruction.';
  el.hint.hidden = true;
  const ok = applyDesign(true);
  if (!ok) { S.built = null; S.snapshot = null; }
  const ex = design.example;
  el.question.innerHTML = ex
    ? `${esc(ex.question)}${ex.inputHelp ? `<span class="dz-help">${esc(ex.inputHelp)}</span>` : ''}${ex.note ? `<span class="dz-note">${esc(ex.note)}</span>` : ''}`
    : `${esc(design.title)}: send a byte to see what your circuit does.`;
  const tries = ex?.suggestedInputs ?? [];
  el.input.value = tries[0] ?? 0;
  el.suggest.innerHTML = tries.length ? `<span class="muted small">Try</span> ` + tries.map(v => `<button type="button" class="chip" data-act="suggest" data-v="${v}">${v}</button>`).join('') : '';
  syncPicker();
  say('');
  render();
  fit('readable');
}

function syncPicker() {
  const custom = el.example.querySelector('option[value="__custom"]');
  const known = S.exampleKey && S.examples.some(e => e.example.key === S.exampleKey);
  if (known) { custom.hidden = true; el.example.value = S.exampleKey; }
  else { custom.hidden = false; custom.textContent = S.design?.title ?? 'Your circuit'; el.example.value = '__custom'; }
}

const edited = () => JSON.stringify(S.design) !== JSON.stringify(S.pristine);

async function freshBuild() {
  if (!await confirm('Start a fresh machine?', 'A fresh build clears every neuron\'s memory, the queue, the clock and the timeline, then builds your current design. Nothing carries over.', 'Fresh build')) return;
  rebuild(true);
}

// ---- Save and open ----------------------------------------------------------------------------

function exportDesign() {
  const r = S.engine.exportDesign(S.design);
  if (!r.ok) { say(r.message); return; }
  // Refused: nothing is downloaded and the design still counts as unsaved.
  if (r.refusal || !r.document) { say(r.refusal ?? 'This design could not be saved.'); return; }
  const name = (S.design.title || 'circuit').replace(/[^a-z0-9]+/gi, '-').replace(/^-|-$/g, '').toLowerCase() || 'circuit';
  const url = URL.createObjectURL(new Blob([r.document], { type: 'application/json' }));
  const a = Object.assign(document.createElement('a'), { href: url, download: `${name}.anam-circuit.json` });
  document.body.append(a); a.click(); a.remove();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
  S.pristine = clone(S.design);   // saved: leaving or replacing it no longer loses work
  say(r.errors.length
    ? `Saved ${a.download}. Note: this design does not build yet (${r.errors[0].message}). It will open again only once that is fixed, so keep a working version too.`
    : `Saved ${a.download}. It holds the design only: no memory, clock or timeline.`);
}

$('dz-file').addEventListener('change', async e => {
  const file = e.target.files[0];
  e.target.value = '';
  if (!file) return;
  // Checked in bytes before decoding; the engine checks the decoded length in characters.
  if (file.size > S.limits.maxDocumentBytes) { showImportErrors(file.name, [{ message: 'The file is too large to be a circuit design.' }]); return; }
  const text = await file.text();
  // Parse and validate into a temporary design first; the current work is untouched unless everything passes.
  const r = S.engine.readDocument(text);
  if (!r.ok) { showImportErrors(file.name, [{ message: r.message }]); return; }
  if (!r.valid) { showImportErrors(file.name, r.errors); return; }
  if (edited() && !await confirm('Replace your circuit?', `Open “${r.design.title}”? Your unsaved edits will be replaced. Export them first if you want to keep them.`, 'Open')) return;
  const key = r.design.example?.key;
  loadDesign(r.design, S.examples.some(x => x.example.key === key) ? key : null);
  say(`Opened ${file.name} and built a fresh machine. Nothing has been sent.`);
});

function showImportErrors(name, errors) {
  el.hint.hidden = false;
  el.hint.className = 'dz-hint bad';
  el.hint.innerHTML = `<b>Could not open ${esc(name)}.</b> Your current circuit is unchanged.<ul>${errors.slice(0, 8).map(e =>
    `<li>${e.nodeId ? `${esc(e.nodeId)}${e.line ? `, line ${e.line}` : ''}: ` : ''}${esc(e.message)}</li>`).join('')}</ul>`;
  say(`Could not open ${name}.`);
}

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

// ---- Canvas: one pointer moves a neuron or pans, two pointers pinch-zoom (mouse, pen and touch alike) ----

const pointers = new Map();
let gesture = null;   // { kind: 'node' | 'pan' | 'pinch', ... }

// Selecting a neuron always clears a selected wire, so Delete acts on what the panel shows.
function chooseNode(id) { S.selected = id; S.selectedEdge = null; S.highlight = null; }
function selectNode(id) { chooseNode(id); render(); }
function selectEdge(from, to) { S.selectedEdge = { from, to }; S.selected = null; S.highlight = { from, to }; render(); }

el.canvas.addEventListener('pointerdown', e => {
  if (e.button > 0) return;
  pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
  try { el.canvas.setPointerCapture(e.pointerId); } catch { /* a pointer the browser no longer tracks */ }
  if (pointers.size === 2) {
    const [a, b] = [...pointers.values()];
    gesture = { kind: 'pinch', dist: Math.hypot(a.x - b.x, a.y - b.y) };
    return;
  }
  const p = toCanvas(e.clientX, e.clientY);
  const g = e.target.closest('[data-node]');
  const w = e.target.closest('[data-edge-from]');
  if (g) {
    const n = S.design.nodes.find(x => x.id === g.dataset.node);
    gesture = { kind: 'node', id: n.id, start: p, ox: n.x, oy: n.y, moved: false, before: clone(S.design) };
  } else {
    gesture = { kind: 'pan', start: { x: e.clientX, y: e.clientY }, view: { ...(S.view ?? fitView()) }, moved: false,
      edge: w ? { from: w.dataset.edgeFrom, to: w.dataset.edgeTo } : null };
  }
});

el.canvas.addEventListener('pointermove', e => {
  if (!pointers.has(e.pointerId) || !gesture) return;
  pointers.set(e.pointerId, { x: e.clientX, y: e.clientY });
  if (gesture.kind === 'pinch' && pointers.size === 2) {
    const [a, b] = [...pointers.values()];
    const dist = Math.hypot(a.x - b.x, a.y - b.y);
    const mid = toCanvas((a.x + b.x) / 2, (a.y + b.y) / 2);
    if (dist > 0) zoom(gesture.dist / dist, mid.x, mid.y);
    gesture.dist = dist;
  } else if (gesture.kind === 'node') {
    const p = toCanvas(e.clientX, e.clientY);
    const dx = p.x - gesture.start.x, dy = p.y - gesture.start.y;
    if (!gesture.moved && Math.hypot(dx, dy) < 6) return;
    gesture.moved = true;
    const n = S.design.nodes.find(x => x.id === gesture.id);
    n.x = snap(gesture.ox + dx); n.y = snap(gesture.oy + dy);
    renderCanvas();
  } else if (gesture.kind === 'pan') {
    const dx = e.clientX - gesture.start.x, dy = e.clientY - gesture.start.y;
    if (!gesture.moved && Math.hypot(dx, dy) < 6) return;
    gesture.moved = true;
    const k = gesture.view.w / el.canvas.clientWidth;
    S.autoFit = false;
    S.view = { ...gesture.view, x: gesture.view.x - dx * k, y: gesture.view.y - dy * k };
    renderCanvas();
  }
});

function endPointer(e) {
  if (!pointers.delete(e.pointerId)) return;
  const g = gesture;
  if (pointers.size > 0) { if (g?.kind === 'pinch') gesture = null; return; }
  gesture = null;
  if (!g || e.type === 'pointercancel') return;
  if (g.kind === 'node') {
    if (g.moved) edit(() => {}, { snapshot: g.before });   // one undo step for the whole drag
    else selectNode(g.id);
  } else if (g.kind === 'pan' && !g.moved) {
    if (g.edge) selectEdge(g.edge.from, g.edge.to);
    else if (S.selected || S.selectedEdge) { S.selected = null; S.selectedEdge = null; S.highlight = null; render(); }
  }
}
el.canvas.addEventListener('pointerup', endPointer);
el.canvas.addEventListener('pointercancel', endPointer);

el.canvas.addEventListener('wheel', e => {
  if (!e.ctrlKey && !e.metaKey) return;   // plain wheel scrolls the page
  e.preventDefault();
  const p = toCanvas(e.clientX, e.clientY);
  zoom(Math.exp(e.deltaY * 0.002), p.x, p.y);
}, { passive: false });

let keyMove = null;   // coalesce arrow-key moves into one undo step
el.canvas.addEventListener('keydown', e => {
  const g = e.target.closest('[data-node]');
  const w = e.target.closest('[data-edge-from]');
  if (w && (e.key === 'Enter' || e.key === ' ')) { e.preventDefault(); selectEdge(w.dataset.edgeFrom, w.dataset.edgeTo); return; }
  if (!g) return;
  const id = g.dataset.node;
  if (e.key === 'Enter' || e.key === ' ') {
    e.preventDefault();
    selectNode(id);
    el.node.querySelector('textarea')?.focus();
    return;
  }
  const step = e.shiftKey ? 50 : 10;
  const d = { ArrowLeft: [-step, 0], ArrowRight: [step, 0], ArrowUp: [0, -step], ArrowDown: [0, step] }[e.key];
  if (d) {
    e.preventDefault();
    const now = Date.now();
    if (!keyMove || keyMove.id !== id || now - keyMove.at > 1200) { S.undo.push(clone(S.design)); S.redo = []; }
    keyMove = { id, at: now };
    const n = S.design.nodes.find(x => x.id === id);
    n.x += d[0]; n.y += d[1];
    chooseNode(id);
    present();
    render();
    el.canvas.querySelector(`[data-node="${CSS.escape(id)}"]`)?.focus();
  }
});

// Shortcuts, except while typing in a field (the editor keeps its own undo).
document.addEventListener('keydown', e => {
  if (!S.design || e.target.closest('input, textarea, select, dialog')) return;
  const mod = e.ctrlKey || e.metaKey;
  if (mod && e.key.toLowerCase() === 'z' && !e.shiftKey) { e.preventDefault(); restore(S.undo, S.redo); }
  else if (mod && (e.key.toLowerCase() === 'y' || (e.key.toLowerCase() === 'z' && e.shiftKey))) { e.preventDefault(); restore(S.redo, S.undo); }
  else if (mod) return;
  else if ((e.key === 'Delete' || e.key === 'Backspace') && (S.selected || S.selectedEdge)) { e.preventDefault(); deleteSelected(); }
  else if (e.key === 'a' || e.key === 'A') addNode();
  else if ((e.key === 'd' || e.key === 'D') && S.selected) duplicateNode();
  else if (e.key === 'f' || e.key === 'F') fit();
  else if (e.key === '+' || e.key === '=') zoom(1 / 1.25);
  else if (e.key === '-') zoom(1.25);
  else if (e.key === 'Escape' && (S.selected || S.selectedEdge)) { S.selected = null; S.selectedEdge = null; render(); }
});

// Until the visitor pans or zooms, keep the whole circuit in view as the canvas changes size.
new ResizeObserver(() => { if (!S.design) return; if (S.autoFit) S.view = fitView(); renderCanvas(); }).observe(el.canvas);

document.addEventListener('click', e => {
  const b = e.target.closest('[data-act]');
  if (!b) return;
  const act = b.dataset.act;
  if (act === 'rebuild') rebuild(false);
  else if (act === 'fresh-build') freshBuild();
  else if (act === 'add-node') addNode();
  else if (act === 'duplicate') duplicateNode();
  else if (act === 'delete') deleteSelected();
  else if (act === 'undo') restore(S.undo, S.redo);
  else if (act === 'redo') restore(S.redo, S.undo);
  else if (act === 'zoom-in') zoom(1 / 1.25);
  else if (act === 'zoom-out') zoom(1.25);
  else if (act === 'fit') fit();
  else if (act === 'export') exportDesign();
  else if (act === 'import') $('dz-file').click();
  else if (act === 'connect') addEdge(S.selected, el.node.querySelector('#dz-connect-to')?.value);
  else if (act === 'remove-edge') removeEdge(b.dataset.from, b.dataset.to);
  else if (act === 'select-edge') selectEdge(b.dataset.from, b.dataset.to);
  else if (act === 'select') selectNode(b.dataset.id);
  else if (act === 'suggest') { el.input.value = b.dataset.v; if (!el.send.disabled) sendByte(); }
  else if (act === 'set-input') setInput(S.selected);
  else if (act === 'inspect') inspect(Number(b.dataset.id));
  else if (act === 'goto-line') gotoLine(Number(b.dataset.line));
  else if (act === 'show-hint') { chooseNode('threshold'); render(); gotoLine(2, 'CONST R1 7'); }
  else if (act === 'see-why') seeWhy();
  else if (act === 'focus-example') { el.example.focus(); el.example.scrollIntoView({ block: 'center' }); }
  else if (act === 'event') {
    const ev = S.events[Number(b.dataset.i)];
    if (!ev) return;
    if (ev.kind === 'activation') { chooseNode(ev.from); S.highlight = ev.from; inspect(ev.activationId); }
    else if (ev.kind === 'accepted' || ev.kind === 'rejected' || ev.kind === 'queued') {
      const highlight = ev.from === 'input' ? ev.to : { from: ev.from, to: ev.to };
      const run = ev.kind === 'accepted' && S.events.slice(Number(b.dataset.i)).find(x => x.kind === 'activation' && x.from === ev.to);
      if (run) chooseNode(ev.to);
      S.highlight = highlight;
      if (run) inspect(run.activationId); else render();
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
    el.example.innerHTML = '<optgroup label="Examples">' + S.examples.map(e => `<option value="${esc(e.example.key)}">${esc(e.title)}</option>`).join('')
      + '</optgroup><optgroup label="Your own"><option value="__blank">Blank circuit</option><option value="__custom" hidden>Your circuit</option></optgroup>';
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
