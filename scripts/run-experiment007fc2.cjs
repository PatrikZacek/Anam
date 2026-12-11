// Four bounded worker processes, immutable output, full-case independent-process replay.
const fs=require('fs'),path=require('path'),cp=require('child_process');const {root,hash,verify,history}=require('./verify-experiment007fc2.cjs');
const f=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-F-C2-freeze.json'))),out=path.resolve(process.argv[2]||path.join(root,'results/007fc2-confirmatory-v1'));
verify(f.Sources);verify(f.Binaries);verify(f.Preserved);history();
const committed=cp.spawnSync('git',['show','HEAD:docs/Experiment-007-F-C2-freeze.json'],{cwd:root,encoding:'utf8'});if(committed.status||committed.stdout.trim()!==fs.readFileSync(path.join(root,'docs/Experiment-007-F-C2-freeze.json'),'utf8').trim())throw Error('Freeze not committed at HEAD');
if(fs.existsSync(out))throw Error('Refusing existing output');fs.mkdirSync(out,{recursive:true});
const jobs=f.Seeds.flatMap(s=>f.Tasks.flatMap(t=>f.Policies.flatMap(p=>f.Configurations.map(c=>({Seed:s.Seed,Task:t.Name,First:t.First,Second:t.Second,Policy:p,Configuration:c})))));const rows=[];let next=0,stopped=null;
const save=(n,v)=>fs.writeFileSync(path.join(out,n),JSON.stringify(v,null,2));
function processCase(args,log){return new Promise((resolve,reject)=>{const child=cp.spawn('dotnet',args,{cwd:root,windowsHide:true,stdio:['ignore','pipe','pipe']});const stream=fs.createWriteStream(log,{flags:'wx'});child.stdout.pipe(stream,{end:false});child.stderr.pipe(stream,{end:false});const timer=setTimeout(()=>{child.kill();reject(Error('180 second process limit'));},180000);child.on('error',reject);child.on('close',code=>{clearTimeout(timer);stream.end();code===0?resolve():reject(Error('Case process exit '+code));});});}
async function worker(){while(!stopped){let index=next++;if(index>=jobs.length)return;const j=jobs[index],id=String(index).padStart(3,'0');try{
 const a=path.join(out,id+'-primary'),b=path.join(out,id+'-independent'),args=[f.Tool,j.Configuration,j.Policy,String(j.Seed),String(j.First),String(j.Second)];
 await processCase([...args,a],path.join(out,id+'-primary.log'));await processCase([...args,b],path.join(out,id+'-independent.log'));
 const primary=JSON.parse(fs.readFileSync(path.join(a,'result.json'))),replay=JSON.parse(fs.readFileSync(path.join(b,'result.json')));
 if(primary.Primary.TraceSha256!==replay.Primary.TraceSha256||!primary.FreshReplayExact||!replay.FreshReplayExact)throw Error('Exact replay mismatch');
 rows.push({...j,...primary.Primary,Index:index,TracePath:path.relative(root,path.join(a,'trace.json.gz')).replaceAll('\\','/'),ReplayTracePath:path.relative(root,path.join(b,'trace.json.gz')).replaceAll('\\','/'),FreshReplayExact:true,IndependentReplayExact:true,ReplayResources:[primary.Fresh,replay.Primary,replay.Fresh]});rows.sort((a,b)=>a.Index-b.Index);save('results.json',rows);console.log('VERIFIED '+rows.length+'/432 '+id);
 }catch(e){stopped={Reason:String(e),Case:j,Index:index};save('STOPPED.json',stopped);}}}
(async()=>{await Promise.all(Array.from({length:4},()=>worker()));verify(f.Sources);verify(f.Binaries);verify(f.Preserved);save(stopped?'STOPPED.json':'COMPLETE.json',stopped||{Cases:rows.length,IndependentReplay:true,FreshReplay:true,FreezeSha256:hash('docs/Experiment-007-F-C2-freeze.json')});if(stopped)process.exitCode=2;})();
