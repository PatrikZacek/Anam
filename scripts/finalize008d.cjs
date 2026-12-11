const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib'),readline=require('readline');
const root=path.resolve(__dirname,'..'),historical='D:/02_DEV/GIT/Anam';
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p)));
const write=(p,o)=>fs.writeFileSync(path.join(root,p),JSON.stringify(o,null,2),{flag:'wx'});
async function digest(p){const h=crypto.createHash('sha256');for await(const b of fs.createReadStream(p))h.update(b);return h.digest('hex');}
function walk(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>['bin','obj'].includes(e.name)?[]:e.isDirectory()?walk(path.join(dir,e.name)):[path.join(dir,e.name)]);}
(async()=>{
 const preservation=[];
 for(const r of read('docs/Experiment-008-D1-preimages.json').files){const actual=await digest(path.join(historical,r.path));preservation.push({path:r.path,sha256:actual,pass:actual===r.sha256});}
 if(preservation.some(r=>!r.pass))throw Error('Historical file changed');
 const frozen=JSON.parse(fs.readFileSync(path.join(historical,'docs/Experiment-008-C2-freeze.json'))).inputs;
 for(const r of frozen)if(await digest(path.join(historical,r.path))!==r.sha256)throw Error('C2 frozen input changed: '+r.path);
 const replay=[];
 for(const [a,b] of [['mechanics02','mechanics-replay'],['preflight01','preflight-replay']])for(const name of ['results.json','traces.jsonl.gz']){
  const x=await digest(path.join(root,'results',a,name)),y=await digest(path.join(root,'results',b,name));replay.push({primary:a,replay:b,artifact:name,sha256:x,match:x===y});
 }
 if(replay.some(r=>!r.match))throw Error('Replay mismatch');
 let failure;
 for await(const line of readline.createInterface({input:fs.createReadStream(path.join(root,'results/preflight01/traces.jsonl.gz')).pipe(zlib.createGunzip()),crlfDelay:Infinity})){
  const r=JSON.parse(line);if(r.requested===160)failure=r;
 }
 const resources=fs.readdirSync(path.join(root,'results')).filter(n=>n.endsWith('.json')&&n!=='').map(n=>({path:'results/experiment-008-d1/'+n,...read('results/'+n)}));
 write('docs/Experiment-008-D1-preservation.json',{status:'PASS',preservedFiles:preservation.length,C2FrozenInputs:frozen.length,files:preservation});
 write('docs/Experiment-008-D1-results.json',{version:'008D-v1',status:'008_D1_BLOCKED',decision:'D2_NOT_RUN',scientificCases:0,
  mechanics:read('results/mechanics02/results.json'),failedDevelopment:read('results/mechanics01/results.json'),preflight:read('results/preflight01/results.json'),failure,
  reservation:{perVmLimit:100000,beforeDequeue:16424,recordsAtFailure:83578,sum:100002,aggregateLimit:200000},replay,
  historicalRegression:read('results/historical-c2/results.json'),preservedFiles:preservation.length,verifiedC2FrozenInputs:frozen.length,resources,
  limitations:['No full-case admission; live subset already fails.','No scientific efficacy, statistics, seeds or prospective freeze.','S learner available; decorrelated scientific schedule not finalized.','D1 mechanics do not establish general architectural equivalence.','Working-set measurements are sampled, not OS hard caps.']});
 const sources=walk(path.join(root,'src')).concat(walk(path.join(root,'tests'))).filter(f=>/\.(cs|csproj)$/.test(f));
 sources.push(path.join(root,'Anam.Experiment008D.sln'),path.join(root,'NuGet.Config'),...walk(path.join(root,'scripts')));
 const out=fs.createWriteStream(path.join(root,'docs/Experiment-008-D1-source.jsonl.gz'),{flags:'wx'});const gzip=zlib.createGzip();gzip.pipe(out);
 const sourceManifest=[];for(const f of sources){const b=fs.readFileSync(f),p=path.relative(root,f).replaceAll('\\','/');sourceManifest.push({path:p,sha256:hash(b),bytes:b.length});if(!gzip.write(JSON.stringify({path:p,sha256:hash(b),base64:b.toString('base64')})+'\n'))await new Promise(r=>gzip.once('drain',r));}gzip.end();await new Promise((r,j)=>{out.on('finish',r);out.on('error',j)});
 write('docs/Experiment-008-D1-source-manifest.json',sourceManifest);
 const publish=walk(path.join(root,'docs')).concat(walk(path.join(root,'results')),[path.join(root,'Anam.Experiment008D.sln')],walk(path.join(root,'scripts')),walk(path.join(root,'tests/Anam.Evidence.Tests')),sources.filter(f=>/Experiment008D[^/\\]*\.cs$/.test(f)));
 const unique=[...new Set(publish)],artifacts=[];
 for(const f of unique){let p=path.relative(root,f).replaceAll('\\','/');if(p.startsWith('results/'))p=p.replace('results/','results/experiment-008-d1/');artifacts.push({path:p,sha256:await digest(f),bytes:fs.statSync(f).size});}
 write('docs/Experiment-008-D1-manifest.json',{status:'008_D1_BLOCKED',decision:'D2_NOT_RUN',artifacts});
 console.log(JSON.stringify({replay,preserved:preservation.length,frozen:frozen.length,artifacts:artifacts.length}));
})().catch(e=>{console.error(e);process.exitCode=1;});
