const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const root=path.resolve(__dirname,'..'),hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const freeze=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-E-freeze.json')));
function verify(){for(const s of freeze.Sources)if(hash(fs.readFileSync(path.join(root,s.Path)))!==s.Sha256)throw Error('Frozen source changed: '+s.Path)}
const out=path.resolve(process.argv[2]||path.join(root,'results/007e-confirmatory'));if(fs.existsSync(out))throw Error('Output exists');fs.mkdirSync(out,{recursive:true});
function batch(seed,group,targets){
  const dirs=[];
  for(const repeat of ['first','independent']){
    verify();const dir=path.join(out,group,`${seed}-${repeat}`);dirs.push(dir);
    const args=['tests/Anam.Tests/bin/Debug/net10.0/Anam.Tests.dll',targets?'007e-sealed':'007e-batch',String(seed),dir];if(targets)args.push(targets);
    const result=cp.spawnSync('dotnet',args,{cwd:root,stdio:'inherit',timeout:180000,windowsHide:true});
    if(result.error||result.status!==0){fs.writeFileSync(path.join(out,'STOPPED.json'),JSON.stringify({Seed:seed,Group:group,Status:'EXECUTION_OR_RESOURCE_BLOCKED',Error:String(result.error||result.status)}));throw Error('Stopped frozen run');}
    verify();
  }
  for(const f of fs.readdirSync(dirs[0]).filter(f=>f.endsWith('.json.gz'))){if(hash(fs.readFileSync(path.join(dirs[0],f)))!==hash(fs.readFileSync(path.join(dirs[1],f))))throw Error('Independent replay mismatch '+f);}
  console.log('INDEPENDENT REPLAY VERIFIED',group,seed);
  return JSON.parse(fs.readFileSync(path.join(dirs[0],'results.json')));
}
const rows=[];for(const s of freeze.PublicSeeds)rows.push(...batch(s.Seed,'public'));
fs.writeFileSync(path.join(out,'public-results.json'),JSON.stringify(rows,null,2));
const gate=rows.some(r=>r.First===6&&r.Second===8&&r.Policy!=='Systematic'&&r.Solved);
const sealed=[];if(gate)for(const s of freeze.SealedSeeds)sealed.push(...batch(s.Seed,'sealed',freeze.SealedTargets.map(t=>`${t.First},${t.Second}`).join(';')));
fs.writeFileSync(path.join(out,'sealed-results.json'),JSON.stringify({Status:gate?'EXECUTED':'SKIPPED_PUBLIC_GATE',Rows:sealed},null,2));
verify();fs.writeFileSync(path.join(out,'COMPLETE.json'),JSON.stringify({PrimaryCases:rows.length,IndependentReplay:true,SealedCases:sealed.length}));
