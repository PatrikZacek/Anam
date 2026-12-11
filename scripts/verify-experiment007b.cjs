const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-B-manifest.json')));
for(const row of [...manifest.Artifacts,...manifest.SourceFiles,...manifest.PreservedEvidence])if(hash(fs.readFileSync(path.join(root,row.Path)))!==row.Sha256)throw Error('Hash mismatch: '+row.Path);
const expected=fs.readFileSync(path.join(root,'docs/Experiment-007-B-traces.json.gz'));
if(process.argv.length<3)throw Error('Supply one or two independently produced 007b trace paths');
for(const file of process.argv.slice(2))if(!fs.readFileSync(file).equals(expected))throw Error('Replay mismatch: '+file);
console.log('PASS 007-B exact compressed replay, source/artifact manifest and preserved evidence hashes');
