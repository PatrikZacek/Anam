// Checks of the built site: the exported WebAssembly of Motion Lab and the sentences its pages make from it.
//   node playground/tests/site.mjs [SITE_DIR]
// build.ps1 runs this after the site is built when Node.js is installed.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const site = resolve(process.argv[2] ?? resolve(dirname(fileURLToPath(import.meta.url)), '../artifacts/site'));
const load = file => import(pathToFileURL(resolve(site, file)).href);
const data = name => readFileSync(resolve(site, 'motion/data', name), 'utf8');
const { startMotionEngine } = await load('engine.js');
const { change, reached, stake } = await load('motion/words.js');
const api = await startMotionEngine();
const ok = res => { assert.equal(res.ok, true, res.message); return res; };
const MOVES = ['Cross', 'Open'];

const checks = {
  'six: an edited comparison is refused and the open start stays usable'() {
    for (const id of ['01', '08']) {
      const text = data(`six-${id}.json`);
      ok(api.sixOpen(id, text));
      const answer = JSON.stringify(ok(api.sixProbe(3, 0, false)));
      for (const edit of [f => { f.WithoutMemory[3].Known = 63; }, f => { f.WithoutMemory[2] = null; }]) {
        const file = JSON.parse(text);
        edit(file);
        assert.equal(api.sixOpen(id, JSON.stringify(file)).code, 'damaged');
        assert.equal(JSON.stringify(api.sixProbe(3, 0, false)), answer);
      }
    }
  },
  'signs: probes before and after practice leave their machine alone'() {
    for (const id of ['01', '02']) {
      ok(api.signsOpen(id, data(`signs-${id}.json`)));
      ok(api.signsPracticeStart());
      while (!ok(api.signsPractice(200)).practice.finished);
      for (const practiced of [false, true]) for (const k of [0, 1])
        assert.ok(ok(api.signsAsk(k, true, practiced)).probe.stateUnchanged && ok(api.signsDirect(k, practiced)).probe.stateUnchanged);
    }
  },
  'feedback: the prompt names the move that was really chosen'() {
    ok(api.feedbackOpen('02', data('feedback-02.json')));
    ok(api.feedbackStart());
    let before = ok(api.feedbackNext(0, true)).round;
    assert.equal(ok(api.feedbackReport(false)).answer.reactions[0].to, '0D');
    assert.equal(api.feedbackReport(false).code, 'not-ready');
    assert.equal(change(before, ok(api.feedbackNext(0, true)).round, MOVES), 'The quick robot switched from Cross to Open.');
    assert.equal(change(before, ok(api.feedbackNext(1, true)).round, MOVES), '', 'another sign');
    assert.equal(change(before, ok(api.feedbackNext(0, false)).round, MOVES), '', 'another rule');
    ok(api.feedbackOpen('01', data('feedback-01.json')));
    before = ok(api.feedbackStart()).round;
    ok(api.feedbackReport(false));
    assert.equal(change(before, ok(api.feedbackNext(0, false)).round, MOVES), 'The quick robot changed its byte and still picks Cross.');
  },
  'joints: the exam names the place before and after the switch'() {
    const word = hit => hit ? 'reached' : 'missed';
    ok(api.jointsPracticeStart('01', 'D'));
    for (let part = 0; part < 2; part++) {
      let p;
      do p = ok(api.jointsPractice(200)).practice; while (!p.partDone);
      assert.deepEqual(p.sides.map(s => reached(s.exam, word)), ['left reached, right reached', 'left reached, right missed'], `part ${part + 1}`);
      assert.deepEqual(p.sides[1].exam.targets, part ? [false, true] : [true, false], 'the order of the cues');
    }
    assert.equal(reached({ left: false, right: true }, word), 'left missed, right reached');
  },
  'joints: the prompt knows which pair is on trial'() {
    assert.match(stake(ok(api.jointsJudge()).attempt), /yes once more .* no three times/);
    ok(api.jointsReport(false));
    assert.equal(api.jointsReport(false).code, 'not-ready');
    assert.match(stake(ok(api.jointsNext(1)).attempt), /other target/);
    assert.match(stake(ok(api.jointsNext(0)).attempt), /yes two more times .* no twice/);
  },
};
let failed = 0;
for (const [name, run] of Object.entries(checks)) {
  try { run(); console.log('PASS ' + name); } catch (e) { failed++; console.error(`FAIL ${name}\n${e.message}`); }
}
console.log(failed ? `${failed} site checks failed.` : 'All site checks passed.');
process.exit(failed ? 1 : 0);
