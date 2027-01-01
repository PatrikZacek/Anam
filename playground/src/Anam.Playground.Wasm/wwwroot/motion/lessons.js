// Shows one lesson at a time. The address decides which: #moves, #signs, #feedback, #joints, or any place inside them.
import { lesson as moves } from './motion.js?v=dev';
import { lesson as signs } from './signs.js?v=dev';
import { lesson as feedback } from './feedback.js?v=dev';
import { lesson as joints } from './joints.js?v=dev';

const lessons = { moves, signs, feedback, joints };
const panels = [...document.querySelectorAll('[data-lesson]')];
let current = null;

function route() {
  const id = location.hash.slice(1), spot = id && document.getElementById(id);
  const name = spot?.closest('[data-lesson]')?.dataset.lesson ?? current ?? 'moves';
  if (name !== current) {
    if (current) lessons[current].leave();
    current = name;
    for (const p of panels) p.hidden = p.dataset.lesson !== name;
    for (const a of document.querySelectorAll('#mo-lessons a')) a.hash === '#' + name ? a.setAttribute('aria-current', 'true') : a.removeAttribute('aria-current');
    document.querySelector('.skip').href = `#${name}-lab`;
    document.title = `${document.querySelector(`#${name} h1`).textContent} · Motion Lab · Anam Playground`;
    lessons[name].enter();
  }
  if (id in lessons) scrollTo({ top: 0, behavior: 'instant' });
  else spot?.scrollIntoView({ behavior: 'instant', block: 'start' });
}
addEventListener('hashchange', route);
route();
