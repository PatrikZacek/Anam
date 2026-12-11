const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-C-manifest.json')));
for(const row of [...manifest.Artifacts,...manifest.SourceFiles,...manifest.PreservedEvidence])if(sha(fs.readFileSync(path.join(root,row.Path)))!==row.Sha256)throw Error('Hash mismatch: '+row.Path);
let compared=0;for(let i=2;i<process.argv.length;i++){let expected='Experiment-007-C-traces.json.gz';let arg=process.argv[i];if(arg==='--007b'||arg==='--007'){expected=arg==='--007b'?'Experiment-007-B-traces.json.gz':'Experiment-007-traces.json.gz';arg=process.argv[++i];}if(!arg||!fs.readFileSync(arg).equals(fs.readFileSync(path.join(root,'docs',expected))))throw Error('Replay mismatch: '+arg);compared++;}
if(!compared)throw Error('Supply independently generated trace paths');
console.log('PASS 007-C source/artifact manifest, preserved historical evidence and '+compared+' exact compressed replays');
