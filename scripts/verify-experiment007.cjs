// CPU-only streaming integrity verifier. Run from repository root.
const fs = require('node:fs');
const crypto = require('node:crypto');
async function hash(file) {
  const h = crypto.createHash('sha256');
  for await (const chunk of fs.createReadStream(file)) h.update(chunk);
  return h.digest('hex').toUpperCase();
}
(async () => {
  const manifest = JSON.parse(fs.readFileSync('docs/Experiment-007-manifest.json'));
  const freeze = JSON.parse(fs.readFileSync('docs/Experiment-007-freeze.json'));
  for (const f of [...manifest.Files, ...freeze.PreviousSourceAndEvidence]) {
    const file = f.PreservedAt || f.Path;
    if (await hash(file) !== f.Sha256) throw Error('Hash mismatch: ' + file);
  }
  if (process.argv[2] && await hash(process.argv[2]) !== manifest.ReplaySha256)
    throw Error('Independent compressed replay mismatch');
  if (freeze.Status !== 'NOT_FROZEN_FOR_SCIENTIFIC_EXECUTION') throw Error('Unexpected scientific freeze');
  console.log('Verified engineering evidence and preserved prior files. Joint synthesis remains NOT_RUN; scientific configuration is NOT_FROZEN.');
})().catch(e => { console.error(e); process.exit(1); });
