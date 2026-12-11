const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const manifest=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-D-manifest.json')));
for(const row of [...manifest.Artifacts,...manifest.SourceFiles,...manifest.PreservedEvidence])if(sha(fs.readFileSync(path.join(root,row.Path)))!==row.Sha256)throw Error('Hash mismatch: '+row.Path);
const older={'--007c':'Experiment-007-C-traces.json.gz','--007b':'Experiment-007-B-traces.json.gz','--007':'Experiment-007-traces.json.gz'};
let compared=0;for(let i=2;i<process.argv.length;i++){let expected='Experiment-007-D-traces.json.gz',file=process.argv[i];if(older[file]){expected=older[file];file=process.argv[++i];}if(!file||!fs.readFileSync(file).equals(fs.readFileSync(path.join(root,'docs',expected))))throw Error('Replay mismatch: '+file);compared++;}
if(!compared)throw Error('Supply independently generated traces');console.log('PASS 007-D manifest, preserved evidence and '+compared+' exact compressed replays');
