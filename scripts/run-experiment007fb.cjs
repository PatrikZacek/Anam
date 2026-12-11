const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const root=path.resolve(__dirname,'..'),read=p=>JSON.parse(fs.readFileSync(p)),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const frozen=read(path.join(root,'docs/Experiment-007-F-B-freeze.json')),out=path.join(root,'results/007fb-confirmatory-v1');
if(fs.existsSync(out))throw Error('Refusing existing run directory');fs.mkdirSync(out,{recursive:true});
const verify=()=>{for(const s of frozen.Sources)if(hash(path.join(root,s.Path))!==s.Sha256)throw Error('Frozen dependency changed '+s.Path)};
const rows=[],start=Date.now();let active;
try {
 for(const s of frozen.Seeds)for(const task of frozen.Tasks)for(const policy of frozen.Policies)for(const generator of frozen.Generators){
  active={Seed:s.Seed,Task:task.Name,First:task.First,Second:task.Second,Policy:policy,Generator:generator};
  const key=`${s.Seed}/${task.First}-${task.Second}-${policy}-${generator}`,results=[];
  for(const repetition of ['first','replay']){
   verify();const dir=path.join(out,key,repetition);fs.mkdirSync(dir,{recursive:true});
   const processStart=Date.now(),r=cp.spawnSync('dotnet',[path.join(root,'tools/Anam.Experiment007FB/bin/Release/net10.0/Anam.Experiment007FB.dll'),generator,policy,String(s.Seed),String(task.First),String(task.Second),dir],{cwd:root,windowsHide:true,encoding:'utf8',timeout:60000,maxBuffer:4*1024*1024});
   fs.writeFileSync(path.join(dir,'process.json'),JSON.stringify({ExitCode:r.status,Signal:r.signal,WallSeconds:(Date.now()-processStart)/1000,Error:r.error?String(r.error):null,Stdout:r.stdout,Stderr:r.stderr},null,2),{flag:'wx'});
   verify();if(r.error||r.status!==0)throw Error(`Execution/resource stop ${key}/${repetition}: ${r.error||r.stderr||r.status}`);
   results.push(read(path.join(dir,'result.json')));
  }
  const [a,b]=results,deterministic=r=>{const {CpuMilliseconds,WallMilliseconds,PeakWorkingSetBytes,...rest}=r;return rest;};
  if(JSON.stringify(deterministic(a))!==JSON.stringify(deterministic(b)))throw Error('Independent process replay mismatch '+key);
  if(a.TraceSha256!==hash(path.join(out,key,'first/trace.json.gz'))||b.TraceSha256!==hash(path.join(out,key,'replay/trace.json.gz')))throw Error('Trace hash mismatch '+key);
  rows.push({...a,Task:task.Name,ExactIndependentReplay:true,TracePath:path.relative(root,path.join(out,key,'first/trace.json.gz')).replaceAll('\\','/'),ReplayTracePath:path.relative(root,path.join(out,key,'replay/trace.json.gz')).replaceAll('\\','/'),ReplayResources:{CpuMilliseconds:b.CpuMilliseconds,WallMilliseconds:b.WallMilliseconds,PeakWorkingSetBytes:b.PeakWorkingSetBytes}});
  fs.writeFileSync(path.join(out,'progress.json'),JSON.stringify({CompletedCases:rows.length,Planned:216,Last:active,WallSeconds:(Date.now()-start)/1000}));console.log(`${rows.length}/216 ${s.Seed} ${task.Name} ${policy} ${generator}: solved=${a.Solved} attempts=${a.Evaluations}; exact replay`);
 }
 fs.writeFileSync(path.join(out,'COMPLETE.json'),JSON.stringify({Status:'COMPLETED_FROZEN_V1',Cases:rows.length,WallSeconds:(Date.now()-start)/1000}),{flag:'wx'});
}catch(e){fs.writeFileSync(path.join(out,'STOPPED.json'),JSON.stringify({Status:'ENGINEERING_OR_RESOURCE_BLOCKED',ActiveCase:active,CompletedCases:rows.length,RemainingUnverifiedCases:216-rows.length,Reason:String(e),WallSeconds:(Date.now()-start)/1000},null,2),{flag:'wx'});console.error(e);process.exitCode=2;}
finally{fs.writeFileSync(path.join(out,'results.json'),JSON.stringify(rows,null,2),{flag:'wx'});}
