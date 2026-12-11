const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process'),zlib=require('zlib');
const {root,sha,historical}=require('./verify-experiment007g.cjs');
const out=path.join(root,'results/007g-frozen');
for(const p of [out,path.join(root,'docs/Experiment-007-G-freeze.json'),path.join(root,'docs/Experiment-007-G-seeds.json'),path.join(root,'docs/Experiment-007-G-source.json.gz')])if(fs.existsSync(p))throw Error('Refusing existing freeze output '+p);
const primary='results/007g-engineering-sealed',replay='results/007g-engineering-sealed-replay';
const engineering=JSON.parse(fs.readFileSync(path.join(root,primary,'results.json'))),independent=JSON.parse(fs.readFileSync(path.join(root,replay,'results.json')));
if(engineering.Checks!==independent.Checks||engineering.AlgebraEqualities!==8192||engineering.Resources.length!==12||sha(path.join(root,primary,'traces.json.gz'))!==sha(path.join(root,replay,'traces.json.gz')))throw Error('Engineering replay gate');
for(const x of engineering.Resources)if(x.queries>256||x.MaxActivation>8192||x.CodeBytes>4096||x.Seconds>45||x.PeakWorkingSet>512*1024*1024)throw Error('Resource gate');
const history=historical();const regressions=JSON.parse(fs.readFileSync(path.join(root,'results/007g-historical-01/result.json')));if(regressions.Status!=='PASS')throw Error('Historical regressions');
const runnerEvidence=[];
for(const tag of ['sealed','long'])for(const v of ['J','P','O']){
 const dir=path.join(root,`results/007g-runner-${tag}-${v}`),r=JSON.parse(fs.readFileSync(path.join(dir,'result.json')));
 if(r.Failure||r.Queries>256||r.WallMilliseconds>45000||r.PeakWorkingSetBytes>536870912)throw Error('Runner resource gate');
 require('./analyze-experiment007g.cjs').audit(JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(dir,'trace.json.gz')))));
 runnerEvidence.push(path.join(dir,'result.json'),path.join(dir,'trace.json.gz'));
}
const seeds=[],used=new Set();for(let i=0;i<12;i++){
 const attempts=[];let collision=0,seed,digest,text;
 do{text=`ANAM-007G-v1/confirmatory/${i}`+(collision?`/collision/${collision}`:'');digest=crypto.createHash('sha256').update(text,'ascii').digest();seed=digest.readUInt16LE(0);attempts.push({Text:text,Digest:digest.toString('hex'),Seed:seed});collision++;}while(used.has(seed));
 used.add(seed);seeds.push({Index:i,Seed:seed,Digest:digest.toString('hex'),Derivation:text,Attempts:attempts});
}
fs.mkdirSync(path.join(out,'bin'),{recursive:true});
const binaryDir=path.join(root,'tools/Anam.Experiment007G/bin/Debug/net10.0');
for(const name of fs.readdirSync(binaryDir))if(fs.statSync(path.join(binaryDir,name)).isFile())fs.copyFileSync(path.join(binaryDir,name),path.join(out,'bin',name));
fs.writeFileSync(path.join(root,'docs/Experiment-007-G-seeds.json'),JSON.stringify({Version:'ANAM-007G-v1',Seeds:seeds},null,2),{flag:'wx'});
function walk(directory){return fs.readdirSync(directory,{withFileTypes:true}).flatMap(x=>['bin','obj','.git'].includes(x.name)?[]:x.isDirectory()?walk(path.join(directory,x.name)):[path.join(directory,x.name)]);}
const sourcePaths=[...walk(path.join(root,'src')).filter(x=>/\.(cs|csproj)$/.test(x)),...walk(path.join(root,'tests/Anam.ActiveCredit.Tests')),...walk(path.join(root,'tools/Anam.Experiment007G')),
 ...['verify','run','analyze','freeze','restore'].map(x=>path.join(root,`scripts/${x}-experiment007g.cjs`)),...['feasibility.md','preregistration.md','seeds.json'].map(x=>path.join(root,`docs/Experiment-007-G-${x}`)),path.join(root,'Anam.sln')];
const paths=[...new Set(sourcePaths)].sort();const entry=file=>({Path:path.relative(root,file).replaceAll('\\','/'),Sha256:sha(file)});
const sources=paths.map(entry),binaries=fs.readdirSync(path.join(out,'bin')).map(n=>entry(path.join(out,'bin',n)));
fs.writeFileSync(path.join(root,'docs/Experiment-007-G-source.json.gz'),zlib.gzipSync(Buffer.from(JSON.stringify({Version:'ANAM-007G-v1',Files:[...paths,...binaries.map(x=>path.join(root,x.Path))].map(file=>({...entry(file),Base64:fs.readFileSync(file).toString('base64')}))}))),{flag:'wx'});
const evidence=[...['results.json','traces.json.gz'].flatMap(x=>[path.join(root,primary,x),path.join(root,replay,x)]),path.join(root,'results/007g-historical-01/result.json'),...runnerEvidence].map(entry);
const freeze={Version:'ANAM-007G-v1',Status:'FROZEN',BaseCommit:'8ee8046',CreatedUtc:new Date().toISOString(),
 Gates:['PAIR_PROBE_CREDIT_EXACT','VM_NATIVE_PROBE_CONSTRUCTION','LABEL_ISOLATION_PASS','REPLAY_PASS','RESOURCE_FEASIBILITY_PASS','HISTORICAL_PRESERVATION_PASS'],
 Sources:sources,Binaries:binaries,SourceBundle:entry(path.join(root,'docs/Experiment-007-G-source.json.gz')),EngineeringEvidence:evidence,Engineering:engineering,Historical:history,
 Runner:'results/007g-frozen/bin/Anam.Experiment007G.dll',Sdk:cp.execFileSync('dotnet',['--version'],{encoding:'utf8'}).trim(),Node:process.version,
 Seeds:seeds,Tasks:[{Name:'half-adder',First:6,Second:8},{Name:'half-subtractor',First:6,Second:2},{Name:'OR-XNOR',First:14,Second:9}],
 Variants:['J','P','O'],PrimaryCases:72,SecondaryCases:36,ExecutionsPerCase:2,MaximumQueries:256,MaximumActivations:1280,MaximumVmInstructions:10485760,CaseSeconds:45,ExternalTimeoutSeconds:180,ProcessMemoryBytes:536870912,
 Registration:'docs/Experiment-007-G-preregistration.md',Analysis:'scripts/analyze-experiment007g.cjs'};
fs.writeFileSync(path.join(root,'docs/Experiment-007-G-freeze.json'),JSON.stringify(freeze,null,2),{flag:'wx'});
console.log('FROZEN',engineering.Checks,'checks;',sources.length,'source inputs;',seeds.map(x=>x.Seed).join(','));
