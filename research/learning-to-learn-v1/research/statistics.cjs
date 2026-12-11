const assert = require('node:assert/strict');
const fs = require('node:fs');
const {save} = require('./plans.cjs');

function mean(values) {
  assert(values.length > 0 && values.every(Number.isFinite));
  return values.reduce((total, value) => total + value, 0) / values.length;
}

function signTest(positive, negative) {
  const n = positive + negative;
  if (!n) return 1;
  let term = 2 ** (-n), tail = term;
  for (let k = 1; k <= Math.min(positive, negative); k++) {
    term *= (n - k + 1) / k;
    tail += term;
  }
  return Math.min(1, 2 * tail);
}

function holm(p) {
  const sorted = p.map((value, i) => ({value, i})).sort((a, b) => a.value - b.value);
  const adjusted = [];
  let running = 0;
  for (const [rank, test] of sorted.entries()) {
    running = Math.max(running, Math.min(1, (p.length - rank) * test.value));
    adjusted[test.i] = running;
  }
  return adjusted;
}

function indexGenerator(seed) {
  let state = seed >>> 0;
  return function draw(n) {
    const stop = Math.floor(0x100000000 / n) * n;
    do {
      state ^= state << 13;
      state ^= state >>> 17;
      state ^= state << 5;
    } while ((state >>> 0) >= stop);
    return (state >>> 0) % n;
  };
}

function quantile(sorted, p) {
  const at = p * (sorted.length - 1);
  const lower = Math.floor(at);
  return sorted[lower] + (at - lower) * (sorted[Math.ceil(at)] - sorted[lower]);
}

function summarize(hs, repetitions = 20000) {
  const strata = [0, 1].map(axis => hs.filter(h => h.axis === axis));
  assert(strata.every(s => s.length > 0));
  const weighted = getter => mean(strata.map(s => mean(s.map(getter))));
  const rng = indexGenerator(0x4a17cab1);
  const estimates = ['B','C'].map(ref => {
    const diff = h => h[ref] - h.A;
    const signs = strata.map((s, axis) => ({axis, n:s.length,
      positive:s.filter(h => diff(h) > 0).length, negative:s.filter(h => diff(h) < 0).length,
      ties:s.filter(h => diff(h) === 0).length,
      meanDifference:mean(s.map(diff)), meanA:mean(s.map(h => h.A)), meanControl:mean(s.map(h => h[ref]))}));
    const meanReference = weighted(h => h[ref]);
    const positive = signs.reduce((a, b) => a+b.positive,0);
    const negative = signs.reduce((a, b) => a+b.negative,0);
    const relative = meanReference > 0 ? 1-weighted(h => h.A)/meanReference : null;
    // All registered histories have 32 outcomes. Cross-multiply before division
    // to recognize exactly 10%, also when equal-weight strata have unequal sizes.
    const numerator = name => strata.reduce((sum,s,i) => sum +
      strata[1-i].length * s.reduce((subtotal,h) => {
        assert(Number.isSafeInteger(32*h[name]));
        return subtotal + 32*h[name];
      },0),0);
    const practicalPass = numerator(ref)>0 && 10*numerator('A')<=9*numerator(ref);
    const samples = [];
    for (let b = 0; b < repetitions; b++) {
      samples.push(mean(strata.map(s => {
        let total = 0;
        for (let i = 0; i < s.length; i++) total += diff(s[rng(s.length)]);
        return total / s.length;
      })));
    }
    samples.sort((a,b) => a-b);
    return {ref, meanA:weighted(h => h.A), meanReference, relative, practicalPass,
      difference:weighted(diff), ci95:[quantile(samples,.025),quantile(samples,.975)],
      degenerate:samples[0] === samples.at(-1), signs, p:signTest(positive,negative)};
  });
  const adjusted = holm(estimates.map(x => x.p));
  return estimates.map((e,i) => ({...e, holm:adjusted[i],
    pass:e.practicalPass && e.ci95[0] > 0 && adjusted[i] <= .05}));
}

function analyze(plan, results) {
  assert.equal(results.length, plan.histories.length);
  const rows = results.map((h,i) => {
    const scheduled = plan.histories[i];
    for (const key of ['id','seed','axis','mismatch']) assert.equal(h[key],scheduled[key]);
    const entries = h.branches.map(b => {
      assert.equal(b.n,32);
      assert(Number.isInteger(b.errors) && b.errors >= 0 && b.errors <= b.n);
      assert.equal(b.taskErrors.reduce((sum,x) => sum+x, 0), b.errors);
      assert.equal(b.positionErrors.reduce((sum,x) => sum+x, 0), b.errors);
      return [b.id, b.errors / b.n];
    });
    const expected = plan.configurations.flatMap(c => c.branches.map(b => b.id)).sort();
    assert.deepEqual(entries.map(e => e[0]).sort(), expected);
    return {id:h.id,axis:h.axis,mismatch:h.mismatch,...Object.fromEntries(entries)};
  });
  return {histories:rows, estimates:summarize(rows)};
}
if (require.main === module) {
  const [planPath, rowsPath, output] = process.argv.slice(2);
  if (planPath === 'test') {
    assert.equal(signTest(6,0),.03125);
    assert.equal(signTest(0,0),1);
    assert.deepEqual(holm([.03125,.01]),[.03125,.02]);
    const hs = [{axis:0,A:.125,B:.25,C:.25},{axis:1,A:.25,B:.5,C:.25}];
    const [b,c] = summarize(hs,10);
    assert.equal(b.relative,.5);
    assert.equal(c.signs[1].ties,1);
    assert.deepEqual(b.ci95,[.1875,.1875]);
    assert(summarize([0,1].map(axis=>({axis,A:9/32,B:10/32,C:10/32})),2)[0].practicalPass);
    console.log('PASS');
  } else {
    const plan = JSON.parse(fs.readFileSync(planPath));
    const results = fs.readFileSync(rowsPath,'utf8').trim().split(/\r?\n/).map(x=>JSON.parse(x));
    save(output,analyze(plan,results));
  }
}
module.exports = {analyze, summarize, signTest, holm};
