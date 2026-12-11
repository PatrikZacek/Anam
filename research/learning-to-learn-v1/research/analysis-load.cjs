const fs = require('node:fs');
const path = require('node:path');
const {analyze} = require('./statistics.cjs');
const {save} = require('./plans.cjs');
const [planPath, resultDir, out] = process.argv.slice(2);
const plan = JSON.parse(fs.readFileSync(planPath));
const samples = fs.readFileSync(path.join(resultDir,'histories.jsonl'),'utf8')
  .trim().split('\n').map(JSON.parse);
const rows = Array.from({length:96},(_,i) => ({...samples[i%samples.length],id:'load-'+i}));
plan.histories = rows.map(({id,seed,axis,mismatch}) => ({id,seed,axis,mismatch}));
const {estimates,histories} = analyze(plan,rows);
save(out,{engineeringOnly:true, independentHistories:samples.length,
  serializedRows:histories.length, computedContrasts:estimates.length,
  serializedBytes:Buffer.byteLength(JSON.stringify({estimates,histories}))});
