// Draws the body the studies simulate, straight from recorded joint positions. World units are metres, the
// picture uses centimetres with y pointing up. Nothing here decides where a hand goes.
const NS = 'http://www.w3.org/2000/svg';
const TOL = 7.5; // within 7 cm after rounding to whole centimetres

function make(tag, attrs, parent) {
  const n = document.createElementNS(NS, tag);
  for (const k in attrs) n.setAttribute(k, attrs[k]);
  parent?.appendChild(n);
  return n;
}
const pt = (x, y) => `${(100 * x).toFixed(2)},${(-100 * y).toFixed(2)}`;
const along = (f, d) => [f[0] + d * Math.cos(f[2]), f[1] + d * Math.sin(f[2])];

// Joint positions of one frame: trunk pose, four legs (knee, foot) and two arms (elbow, hand).
function lines(f) {
  const legs = [0, 1, 2, 3].map(j => [along(f, j % 2 ? .34 : -.34), [f[3 + 4 * j], f[4 + 4 * j]], [f[5 + 4 * j], f[6 + 4 * j]]]);
  const arms = [0, 1].map(j => [along(f, j ? .30 : -.30), [f[19 + 5 * j], f[20 + 5 * j]], [f[21 + 5 * j], f[22 + 5 * j]]]);
  return { legs, arms, trunk: [along(f, -.38), along(f, .38)] };
}
const path = points => points.map(p => pt(...p)).join(' ');

/** Left hand: a circle. Right hand: a diamond. The same shapes mark their targets. */
export function mark(hand, x, y, r, cls, parent) {
  return hand === 0 ? make('circle', { cx: x, cy: y, r, class: cls }, parent)
    : make('path', { d: `M${x} ${y - r * 1.25}L${x + r * 1.25} ${y}L${x} ${y + r * 1.25}L${x - r * 1.25} ${y}Z`, class: cls }, parent);
}

export class Robot {
  constructor(label, { small = false } = {}) {
    this.svg = make('svg', { viewBox: small ? '-90 -106 180 112' : '-92 -108 184 116', class: 'bot' + (small ? ' small' : ''), role: 'img', 'aria-label': label });
    make('rect', { x: -200, y: 0, width: 400, height: 30, class: 'floor' }, this.svg);
    const body = make('g', {}, this.svg);
    this.legs = [0, 1, 2, 3].map(() => make('polyline', { class: 'leg' }, body));
    this.trunk = make('polyline', { class: 'trunk' }, body);
    this.visor = make('g', {}, body);
    make('rect', { x: -9, y: -3.2, width: 18, height: 6.4, rx: 3.2, class: 'visor' }, this.visor);
    make('circle', { cx: -3.6, cy: 0, r: 1.5, class: 'eye' }, this.visor);
    make('circle', { cx: 3.6, cy: 0, r: 1.5, class: 'eye' }, this.visor);
    // Targets sit in front of the legs and behind the arms, so a near miss stays visible.
    this.targets = make('g', {}, body);
    this.planned = make('g', {}, body);
    this.ghost = make('g', { class: 'ghost' }, body);
    this.arms = [0, 1].map(j => make('polyline', { class: 'arm a' + j }, body));
    this.elbows = [0, 1].map(j => make('circle', { r: 2.4, class: 'elbow a' + j }, body));
    this.hands = make('g', {}, body);
    this.small = small;
  }
  aim(targets) {
    this.targets.replaceChildren();
    targets?.forEach((t, hand) => {
      make('rect', { x: t.x - TOL, y: -t.y - TOL, width: 2 * TOL, height: 2 * TOL, rx: 1.5, class: 'target a' + hand }, this.targets);
      mark(hand, t.x, -t.y, 2.4, 'bull a' + hand, this.targets);
      if (!this.small) make('text', { x: t.x, y: -t.y - TOL - 3.6, class: 'tag a' + hand }, this.targets).textContent = hand ? 'R' : 'L';
    });
  }
  // One round target for the right hand, in centimeters. ANAM-038 scores the distance to its center.
  ring(p, r) {
    this.targets.replaceChildren();
    if (!p) return;
    make('circle', { cx: p.x, cy: -p.y, r, class: 'target a1' }, this.targets);
    make('circle', { cx: p.x, cy: -p.y, r: 1.2, class: 'bull a1' }, this.targets);
  }
  // Where the robot meant to put its hands. Drawn larger, so it stays visible around a target in the same place.
  plan(spots) {
    this.planned.replaceChildren();
    const r = TOL + 2;
    spots?.forEach((t, hand) => make('rect', { x: t.x - r, y: -t.y - r, width: 2 * r, height: 2 * r, rx: 3, class: 'planned a' + hand }, this.planned));
  }
  outline(frame) {
    this.ghost.replaceChildren();
    if (!frame) return;
    lines(frame).arms.forEach(a => make('polyline', { points: path(a) }, this.ghost));
    lines(frame).arms.forEach((a, hand) => mark(hand, 100 * a[2][0], -100 * a[2][1], 5.6, '', this.ghost));
  }
  pose(f) {
    const { legs, arms, trunk } = lines(f);
    legs.forEach((l, i) => this.legs[i].setAttribute('points', path(l)));
    arms.forEach((l, i) => {
      this.arms[i].setAttribute('points', path(l));
      this.elbows[i].setAttribute('cx', 100 * l[1][0]);
      this.elbows[i].setAttribute('cy', -100 * l[1][1]);
    });
    this.trunk.setAttribute('points', path(trunk));
    this.visor.setAttribute('transform', `translate(${100 * f[0]} ${-100 * f[1]}) rotate(${-f[2] * 180 / Math.PI})`);
    this.hands.replaceChildren();
    arms.forEach((l, hand) => mark(hand, 100 * l[2][0], -100 * l[2][1], 3.6, 'hand a' + hand, this.hands));
  }
  // t runs from 0 to 20. Between two recorded poses the joints move in a straight line.
  at(frames, t) {
    const i = Math.min(Math.floor(t), frames.length - 1), next = frames[Math.min(i + 1, frames.length - 1)], w = t - i;
    this.pose(w ? frames[i].map((v, k) => v + w * (next[k] - v)) : frames[i]);
  }
}
