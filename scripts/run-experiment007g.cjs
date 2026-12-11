const fs=require('fs'),path=require('path'),cp=require('child_process'),zlib=require('zlib');
const {audit}=require('./analyze-experiment007g.cjs');
const {root,sha,historical}=require('./verify-experiment007g.cjs');
const out=path.resolve(process.argv[2]);if(fs.existsSync(out))throw Error('Refusing existing output directory');
const freeze=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-freeze.json')));
if(freeze.Status!=='FROZEN')throw Error('Scientific gate not frozen');
for(const x of [...freeze.Sources,...freeze.Binaries])if(sha(path.join(root,x.Path))!==x.Sha256)throw Error('Freeze mismatch '+x.Path);
const detached=process.argv[3]==='--detached';if(!detached)historical();fs.mkdirSync(out,{recursive:true});const cases=[];
const report={Version:'ANAM-007G-v1',PrimaryCases:72,SecondaryCases:36,ExecutionsPerCase:2,HistoricalArtifactsReverified:!detached,
 FreezeCommit:detached?'SEE_ORIGINAL_FREEZE_COMMIT':cp.execFileSync('git',['rev-parse','HEAD'],{cwd:root,encoding:'utf8'}).trim(),Cases:cases};
for(const seed of freeze.Seeds)for(const task of freeze.Tasks)for(const variant of ['J','P','O']){
 const id=`${seed.Index}-${task.Name}-${variant}`,executions=[];
 for(const kind of ['primary','independent']){
  const directory=path.join(out,id+'-'+kind);
  const args=[path.join(root,freeze.Runner),variant,''+seed.Seed,''+task.First,''+task.Second,directory,'ANAM-007G-v1'];
  const p=cp.spawnSync('dotnet',args,{cwd:root,windowsHide:true,encoding:'utf8',timeout:180000,maxBuffer:2*1024*1024});
  fs.writeFileSync(path.join(out,id+'-'+kind+'.log'),(p.stdout||'')+'\n'+(p.stderr||''),{flag:'wx'});
  if(p.status!==0){fs.writeFileSync(path.join(out,'STOP.json'),JSON.stringify({Id:id,Kind:kind,Exit:p.status,Error:p.error?.message}));throw Error('Engineering/resource failure '+id);}
  executions.push(JSON.parse(fs.readFileSync(path.join(directory,'result.json'))));
 }
 if(executions[0].TraceSha256!==executions[1].TraceSha256)throw Error('Independent replay divergence '+id);
 audit(JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(out,id+'-primary/trace.json.gz')))));
 cases.push({Id:id,Task:task.Name,...executions[0],Trace:path.relative(root,path.join(out,id+'-primary/trace.json.gz')).replaceAll('\\','/'),
  IndependentTrace:path.relative(root,path.join(out,id+'-independent/trace.json.gz')).replaceAll('\\','/'),Independent:executions[1]});
 fs.writeFileSync(path.join(out,'results.json'),JSON.stringify(report,null,2));console.log(`PASS ${id} solved=${executions[0].Solved} queries=${executions[0].Queries} (${cases.length}/108)`);
}
