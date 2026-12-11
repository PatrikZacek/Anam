const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const {save} = require('./plans.cjs');
const [planFile, resultDir, closureFile, out] = process.argv.slice(2);
const plan = JSON.parse(fs.readFileSync(planFile));
const manifest = JSON.parse(fs.readFileSync(path.join(resultDir,'manifest.json')));
const hash = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
assert.equal(manifest.planSha256, hash(fs.readFileSync(planFile)));
const bytes = fs.readFileSync(path.join(resultDir,'histories.jsonl'));
assert.equal(hash(bytes),manifest.artifacts.find(f=>f.name==='histories.jsonl').sha256);
const rows = bytes.toString('utf8').trim().split('\n').map(line=>JSON.parse(line));
assert.equal(rows.length,plan.histories.length);
const closureSha256 = hash(fs.readFileSync(closureFile));
const candidates = [];
for (const c of plan.configurations) {
  const arms = c.branches.map(b => {
    const strata = [];
    for (const mismatch of [false,true]) for(const axis of [0,1]) {
      const group = rows.filter(r=>r.mismatch===mismatch && r.axis===axis);
      assert(group.length);
      const values = group.map(r=>r.branches.find(x=>x.id===b.id));
      assert(values.every(x=>x.n===32));
      strata.push({axis,mismatch,n:group.length,
        errors:values.reduce((t,x)=>t+x.errors,0),targetTrials:values.length*32});
    }
    const rate = mismatch => strata.filter(s=>s.mismatch===mismatch)
      .reduce((t,s)=>t+s.errors/s.targetTrials/2,0);
    return {id:b.id,matched:rate(false),mismatched:rate(true),strata};
  });
  candidates.push({id:c.id,mode:c.mode,bound:c.bound,configDigest:hash(JSON.stringify(c)),
    closureSha256,arms});
}
const fixed = candidates.filter(c=>c.mode!=='adaptive').sort((a,b)=>
  a.arms[0].matched-b.arms[0].matched || Number(b.mode==='symmetric')-Number(a.mode==='symmetric'));
const reference = fixed[0];
const adaptives = candidates.filter(c=>c.mode==='adaptive');
for (const c of adaptives) {
  const a=c.arms[0].matched;
  c.relativeVsReset=1-a/c.arms[1].matched;
  c.relativeVsFixed=1-a/reference.arms[0].matched;
}
const minBenefit=c=>Math.min(c.relativeVsReset,c.relativeVsFixed);
adaptives.sort((a,b)=>minBenefit(b)-minBenefit(a) || a.bound-b.bound);
const candidate=adaptives[0];
const selection={candidate:candidate.id,reference:reference.id,meetsDevPointGate:minBenefit(candidate)>=.10};
save(out,{planSha256:manifest.planSha256,closureSha256,candidates,selection});
console.log(JSON.stringify({selection,
  table:candidates.map(c=>[c.id,...c.arms.map(a=>[a.matched,a.mismatched])])}));
