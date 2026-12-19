// Adam: an original robot-dog silhouette with articulated legs and two authored poses.
// Poses are pure presentation: the neuron only ever emits 0 (Stand) or 1 (Sit).
//
// Geometry (viewBox 240x200, ground y=186): rear hip (80,105), front shoulder (165,105).
// Sitting lowers the rear hip to (88,150) and tilts the torso -30deg about it, which keeps the
// front shoulder almost in place, so the front legs only counter-rotate to stay vertical.

const SVG_NS = 'http://www.w3.org/2000/svg';

function leg(id, x, y, far) {
  const shade = far ? 'var(--dog-far)' : 'var(--dog-body)';
  const joint = far ? 'var(--dog-far-joint)' : 'var(--dog-joint)';
  return `
    <g class="leg ${id}" style="transform-origin:${x}px ${y}px">
      <rect x="${x - 6}" y="${y - 4}" width="12" height="46" rx="6" fill="${shade}"/>
      <g class="shin" style="transform-origin:${x}px ${y + 40}px">
        <rect x="${x - 5}" y="${y + 38}" width="10" height="44" rx="5" fill="${shade}"/>
        <rect x="${x - 8}" y="${y + 76}" width="17" height="8" rx="4" fill="${joint}"/>
      </g>
      <circle cx="${x}" cy="${y + 40}" r="6" fill="${joint}"/>
      <circle cx="${x}" cy="${y}" r="8" fill="${joint}"/>
    </g>`;
}

export function createAdam(host, { title }) {
  host.innerHTML = `
  <svg class="adam" viewBox="0 0 240 200" role="img" aria-label="${title}" xmlns="${SVG_NS}">
    <ellipse class="shadow" cx="122" cy="188" rx="78" ry="6"/>
    <g class="torso" style="transform-origin:80px 105px">
      ${leg('rear far', 74, 105, true)}
      ${leg('front far', 159, 105, true)}
      <path class="tail" style="transform-origin:62px 92px" d="M62 92 Q48 80 44 64" stroke="var(--dog-joint)" stroke-width="6" fill="none" stroke-linecap="round"/>
      <circle class="tail-tip" cx="44" cy="62" r="5" fill="var(--accent)"/>
      <rect x="58" y="80" width="128" height="44" rx="20" fill="var(--dog-body)"/>
      <rect x="74" y="90" width="58" height="8" rx="4" fill="var(--dog-panel)"/>
      <circle cx="146" cy="94" r="3" fill="var(--dog-panel)"/><circle cx="156" cy="94" r="3" fill="var(--dog-panel)"/>
      <g class="head" style="transform-origin:178px 88px">
        <rect x="170" y="74" width="14" height="22" rx="6" fill="var(--dog-joint)"/>
        <rect x="174" y="44" width="46" height="38" rx="12" fill="var(--dog-body)"/>
        <rect x="208" y="62" width="24" height="18" rx="7" fill="var(--dog-body)"/>
        <circle cx="229" cy="66" r="3.5" fill="var(--dog-joint)"/>
        <path class="ear" style="transform-origin:186px 46px" d="M182 46 L188 22 L196 46 Z" fill="var(--dog-joint)"/>
        <rect class="visor" x="194" y="52" width="20" height="12" rx="6" fill="var(--dog-visor)"/>
        <circle class="eye" cx="206" cy="58" r="3.6" fill="var(--eye)"/>
      </g>
      ${leg('rear near', 84, 107, false)}
      ${leg('front near', 167, 107, false)}
    </g>
  </svg>`;
  const svg = host.querySelector('svg');
  let pose = 0;
  let pulseTimer;

  function setPose(action) {
    const changed = action !== pose;
    pose = action;
    svg.classList.toggle('sit', action === 1);
    pulse(changed ? 'changed' : 'held');
  }

  // A held pose still needs a visible response: the head nods, the eye flashes, the tail wags.
  function pulse(kind) {
    svg.classList.remove('pulse-changed', 'pulse-held');
    void svg.getBoundingClientRect();
    svg.classList.add(`pulse-${kind}`);
    clearTimeout(pulseTimer);
    pulseTimer = setTimeout(() => svg.classList.remove(`pulse-${kind}`), 900);
  }

  function setMood(mood) { svg.dataset.mood = mood ?? ''; }
  function reset() { pose = 0; svg.classList.remove('sit'); setMood(''); }

  return { setPose, pulse, setMood, reset, get pose() { return pose; } };
}

export function cardSvg(cue, size = 96) {
  const blue = (cue >> 1) === 1;
  const square = (cue & 1) === 1;
  const fill = blue ? 'var(--card-blue)' : 'var(--card-red)';
  const shape = square
    ? `<rect x="26" y="34" width="44" height="44" rx="5" fill="${fill}"/>`
    : `<circle cx="48" cy="56" r="24" fill="${fill}"/>`;
  return `<svg class="card-svg" width="${size}" height="${Math.round(size * 1.2)}" viewBox="0 0 96 115" aria-hidden="true">
    <rect x="3" y="3" width="90" height="109" rx="12" fill="var(--card-paper)" stroke="var(--card-edge)" stroke-width="2"/>
    ${shape}
    <text x="48" y="100" text-anchor="middle" class="card-bits">${(cue >> 1)}${cue & 1}</text>
  </svg>`;
}
