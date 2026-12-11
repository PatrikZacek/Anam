// Replays frozen 007-E only. Does not invoke the revised learner or any new scientific panel.
const fs=require('fs'),path=require('path'),cp=require('child_process'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),out=path.join(root,'results/007fa-historical');
const historical=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-E-results.json')));
const report={Cases:[],Exact:true,NewScientificCases:0};const begin=Date.now();
for(const seed of [...new Set(historical.Primary.map(r=>r.Seed))]){
 const dir=path.join(out,'replay',String(seed));
 if(fs.existsSync(dir))throw Error('Refusing to overwrite replay directory '+dir);
 const r=cp.spawnSync('dotnet',[path.join(root,'tests/Anam.Tests/bin/Debug/net10.0/Anam.Tests.dll'),'007e-batch',String(seed),dir],{cwd:out,windowsHide:true,encoding:'utf8',timeout:180000});
 fs.writeFileSync(path.join(out,`replay-${seed}.log`),r.stdout+'\n'+r.stderr,{flag:'wx'});
 if(r.status!==0)throw Error('Historical replay failed '+seed+': '+r.stderr);
 for(const row of JSON.parse(fs.readFileSync(path.join(dir,'results.json')))){
  const old=historical.Primary.find(x=>x.Seed===row.Seed&&x.First===row.First&&x.Second===row.Second&&x.Policy===row.Policy);
  if(!old||old.TraceSha256!==row.TraceSha256)throw Error('Frozen trace mismatch '+JSON.stringify(row));
  report.Cases.push({Seed:seed,First:row.First,Second:row.Second,Policy:row.Policy,TraceSha256:row.TraceSha256,Exact:true,CpuMilliseconds:row.CpuMilliseconds,PeakWorkingSetBytes:row.PeakWorkingSetBytes});
 }
 console.log('Exact frozen replay',seed,report.Cases.length+'/144');
}
report.WallSeconds=(Date.now()-begin)/1000;
fs.writeFileSync(path.join(out,'replay-verification.json'),JSON.stringify(report,null,2),{flag:'wx'});
