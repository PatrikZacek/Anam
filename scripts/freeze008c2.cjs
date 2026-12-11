'use strict';
const fs=require('fs'),path=require('path'),zlib=require('zlib'),{pipeline}=require('stream/promises'),{once}=require('events');
const {hash}=require('./analyze008c2.cjs'),{histories,conditions}=require('./protocol008c2.cjs');
const read=p=>JSON.parse(fs.readFileSync(p)),artifact=p=>({path:p,sha256:hash(p),bytes:fs.statSync(p).size});
const write=(p,x)=>fs.writeFileSync(p,JSON.stringify(x,null,2),{flag:'wx'});
async function bundle(paths,target){const gz=zlib.createGzip(),done=pipeline(gz,fs.createWriteStream(target,{flags:'wx'}));for(const p of paths){const a=artifact(p);if(a.bytes>8*1024*1024)throw Error('Oversized source/binary record');if(!gz.write(JSON.stringify({...a,contentBase64:fs.readFileSync(p).toString('base64')})+'\n'))await once(gz,'drain');}gz.end();await done;return artifact(target);}
async function main(){
 const pre=read('docs/Experiment-008-C2-preimages.json');for(const a of pre)if(hash(a.path)!==a.sha256)throw Error('Historical change '+a.path);
 const engineering=read('results/experiment-008-c2-engineering/final-analysis-v2/results.json');if(engineering.status!=='ENGINEERING_PREFLIGHT_PASS'||engineering.cases.length!==24)throw Error('Final preflight incomplete');
 const negative=read('results/experiment-008-c2-engineering/watchdog-negative.resources.json');if(negative.status!=='RESOURCE_LIMIT_EXCEEDED')throw Error('Watchdog guard fixture did not stop');
 const required=['statistics-final','final-analysis-v2'];for(const name of required){const r=read('results/experiment-008-c2-engineering/'+name+'.resources.json');if(r.status!=='PASS'||r.exitCode!==0||r.conservativeSumWithWatchdogLifetimePeakBytes>536870912)throw Error('Analysis/resource preflight blocked');}
 const registered=histories();if(new Set(registered.map(h=>h.seed)).size!==40)throw Error('Seed collision');
 write('docs/Experiment-008-C2-seeds.json',{version:'008C2-v1',algorithm:'SHA-256 UTF8 domain, first uint32 little-endian',conditions,histories:registered});
 const sources=new Set(read('docs/Experiment-008-C1B-source-manifest.json').source.map(x=>x.path));
 function scan(dir){for(const e of fs.readdirSync(dir,{withFileTypes:true})){if(e.name==='bin'||e.name==='obj')continue;const p=dir+'/'+e.name;if(e.isDirectory())scan(p);else if(/\.(cs|csproj|cjs|ps1)$/.test(p))sources.add(p);}}
 scan('src');scan('tests/Anam.ContextConfirmation.Tests');scan('tools/Anam.Experiment008C2');
 for(const n of fs.readdirSync('scripts'))if(n.includes('008c2'))sources.add('scripts/'+n);
 for(const n of ['preregistration.md','fsm-specification.md','reproduction.md'])sources.add('docs/Experiment-008-C2-'+n);
 const sourcePaths=[...sources].sort(),binaryPaths=fs.readdirSync('tools/Anam.Experiment008C2/bin/Debug/net10.0').filter(n=>/\.(dll|pdb|json)$/.test(n)).sort().map(n=>'tools/Anam.Experiment008C2/bin/Debug/net10.0/'+n);
 const sourceBundle=await bundle(sourcePaths,'docs/Experiment-008-C2-source.jsonl.gz'),binaryBundle=await bundle(binaryPaths,'docs/Experiment-008-C2-binaries.jsonl.gz');
 const inputs=[...sourcePaths,...binaryPaths,'docs/Experiment-008-C2-seeds.json'].map(artifact);
 inputs.push(sourceBundle,binaryBundle);
 write('docs/Experiment-008-C2-freeze.json',{version:'008C2-v1',status:'PROSPECTIVE_FROZEN',engineeringStatus:'ENGINEERING_PREFLIGHT_PASS',utc:new Date().toISOString(),branch:'experiment/008c2-context-confirmation',profile:'008C1B-D200K',scientificCases:240,replays:240,inputs,sourceBundle,binaryBundle,preimages:artifact('docs/Experiment-008-C2-preimages.json'),engineeringResults:artifact('results/experiment-008-c2-engineering/final-analysis-v2/results.json'),note:'Commit this prospective freeze before any scientific run. Only new 008-C2 files are eligible for staging; dependency source bytes are embedded.'});
 console.log(JSON.stringify({status:'PROSPECTIVE_FROZEN',inputs:inputs.length,sourceEntries:sourcePaths.length,binaryEntries:binaryPaths.length}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
