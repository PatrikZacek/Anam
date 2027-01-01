// What the lessons share: a labeled robot, and a player that shows recorded poses. No learning, no scoring.
import { Robot } from './robot.js?v=dev';

const SLOW = 2;            // one second of motion takes two on screen
const reduced = matchMedia('(prefers-reduced-motion: reduce)');

export const num = n => n.toLocaleString('en-US');
export const bytes = hex => hex.match(/../g).join(' ');
export const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
export const label = (kind, text) => `<span class="badge ${kind === 'Your test' ? 'guided' : 'published'}">${kind}</span> ${text}`;

// The two signs and the two movements of ANAM-039 and 039b.
export const SIGNS = ['Moon', 'Sun'], MOVES = ['Cross', 'Open'];
export const ICON = [
  '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M19 15.5A8.5 8.5 0 0 1 9 4.5a8 8 0 1 0 10 11Z"/></svg>',
  '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="5"/><path class="rays" d="M12 1.5v3M12 19.5v3M1.5 12h3M19.5 12h3M4.6 4.6l2.1 2.1M17.3 17.3l2.1 2.1M19.4 4.6l-2.1 2.1M6.7 17.3l-2.1 2.1"/></svg>',
];
// A planner byte, bit by bit. Only the last bit picks the move.
export const bits = hex => { const b = parseInt(hex, 16).toString(2).padStart(8, '0'); return `<span class="si-bits" aria-label="bits ${b}">${b.slice(0, 4)} ${b.slice(4, 7)}<b>${b[7]}</b></span>`; };
export const tick = (ok, text) => `<li class="${ok ? 'yes' : 'no'}"><span aria-hidden="true">${ok ? '✓' : '✗'}</span> ${text}</li>`;

export function stage(el, name) {
  const bot = new Robot(name);
  el.innerHTML = '<figcaption><b></b><span class="mo-label"></span></figcaption><div class="mo-view"></div><div class="mo-sources"></div><p class="mo-result"></p>';
  el.querySelector('.mo-view').append(bot.svg);
  const part = c => el.querySelector(c);
  return { el, bot, title: part('b'), label: part('.mo-label'), sources: part('.mo-sources'), result: part('.mo-result') };
}

/** Plays one or two attempts on the same clock. `settled` runs when the motion has stopped, `changed` whenever the state does. */
export class Player {
  constructor(root, { settled, changed }) {
    Object.assign(this, { root, settled, changed, pairs: [], time: 0, raf: 0, ready: false });
    root.innerHTML = `<button class="ghost play" type="button">Replay</button>
      <button class="ghost back" type="button" aria-label="One step back">◀</button>
      <input type="range" min="0" max="20" value="0" step="1" aria-label="Time within the one-second attempt">
      <button class="ghost next" type="button" aria-label="One step forward">▶</button>
      <span class="small muted clock">0.00 s</span>`;
    const part = c => root.querySelector(c);
    [this.button, this.slider, this.clock] = [part('.play'), part('input'), part('.clock')];
    this.button.onclick = () => {
      if (!this.ready) return;
      if (this.busy) { this.stop(); this.seek(Math.round(this.time)); this.button.textContent = 'Play'; this.changed(); }
      else this.play(this.time < 20 ? this.time : 0);
    };
    part('.back').onclick = () => this.hold(Math.ceil(this.time) - 1);
    part('.next').onclick = () => this.hold(Math.floor(this.time) + 1);
    this.slider.oninput = () => this.hold(Number(this.slider.value));
  }
  get busy() { return this.raf !== 0; }
  /** Puts attempts on stage in their first pose. Until `play`, the controls do nothing. */
  show(pairs) { this.stop(); this.pairs = pairs; this.ready = false; this.seek(0); }
  stop() { cancelAnimationFrame(this.raf); this.raf = 0; }
  seek(t) {
    this.time = t;
    for (const [view, attempt] of this.pairs) view.bot.at(attempt.frames, t);
    this.slider.value = Math.round(t);
    this.clock.textContent = (t / 20).toFixed(2) + ' s';
  }
  finish() {
    this.stop();
    this.seek(20);
    this.button.textContent = 'Replay';
    this.settled(this.pairs);
    this.changed();
  }
  hold(t) {
    if (!this.ready) return;
    if (t >= 20) return this.finish();
    this.stop();
    this.seek(Math.max(0, t));
    this.button.textContent = 'Play';
    this.changed();
  }
  play(from = 0) {
    this.stop();
    this.ready = true;
    if (reduced.matches) return this.finish();
    this.button.textContent = 'Pause';
    const began = performance.now() - from * 50 * SLOW;
    const tick = now => {
      const t = Math.max(0, (now - began) / (50 * SLOW));
      if (t >= 20) return this.finish();
      this.seek(t);
      this.raf = requestAnimationFrame(tick);
    };
    this.raf = requestAnimationFrame(tick);
    this.changed();
  }
}
