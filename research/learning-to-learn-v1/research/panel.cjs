const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const {histories,configuration,plan,save} = require('./plans.cjs');
const [stage,root] = process.argv.slice(2);
const decision = JSON.parse(fs.readFileSync(path.join(root,'evidence/round1-selection.json')));
assert.equal(decision.selection.meetsDevPointGate,true);
const winner = id => decision.candidates.find(c=>c.id===id);
const a=winner(decision.selection.candidate), c=winner(decision.selection.reference);
const configurations = [configuration(a.id,a.mode,a.bound,['A','B']),configuration(c.id,c.mode,c.bound,['C'])];
if (stage === 'engineering') {
  save(path.join(root,'plans/selected-engineering.json'),
    plan('selected-engineering',histories('sel-eng',2,false),configurations));
} else if (stage === 'freeze') {
  // A 256-bit fresh commitment after development selection; creating the panel twice is an error.
  const key = crypto.randomBytes(32).toString('hex');
  const panel = plan('ANAM-L2L-01-confirmation-v1',histories('confirm-v1',48,false,key),configurations);
  save(path.join(root,'plans/confirmation-v1.json'),panel);
  save(path.join(root,'plans/confirmation-key.json'),{hmac:'sha256',key,domain:'confirm-v1',
    input:'UTF-8 history ID, key encoded as UTF-8 hexadecimal text',purpose:'independent prospective panel'});
} else throw Error('Use engineering or freeze');
