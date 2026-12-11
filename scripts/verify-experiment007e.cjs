const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-E-manifest.json')));
for(const r of [...manifest.SourceFiles,...manifest.Artifacts,...manifest.PreservedEvidence])if(hash(fs.readFileSync(path.join(root,r.Path)))!==r.Sha256)throw Error('Mismatch: '+r.Path);
for(const file of process.argv.slice(2)){if(hash(fs.readFileSync(file))!==hash(fs.readFileSync(path.join(root,'docs/Experiment-007-D-traces.json.gz'))))throw Error('007-D replay mismatch');}
console.log(`PASS 007-E frozen source, ${manifest.PreservedEvidence.length} preserved artifacts, final deliverables and supplied 007-D replays`);
