// Run from the solution root after preregistration/freeze and engineering tests.
// No policies are edited by this orchestrator. Any failed batch stops the study.
const fs=require('fs'),cp=require('child_process'),crypto=require('crypto'),path=require('path');
const freeze=JSON.parse(fs.readFileSync('docs/Experiment-006F-freeze.json'));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const dir='results/006f';fs.mkdirSync(dir,{recursive:true});
const stage=process.argv[2];if(!['primary','controlled','transfer'].includes(stage))throw Error('Specify primary, controlled or transfer');
if(stage==='transfer'&&!fs.existsSync(dir+'/primary-verified.json'))throw Error('Primary verification required before transfer');
const seeds=stage==='transfer'?freeze.SecondarySeeds:freeze.PrimarySeeds;
const verified=[];
for(let pass=1;pass<=2;pass++)for(const seed of seeds){
 const out=`${dir}/${stage}-pass${pass}-${seed}-results.json`;
 if(fs.existsSync(out))throw Error('Refusing overwrite: '+out);
 const r=cp.spawnSync('dotnet',['src/Anam.Cli/bin/Debug/net10.0/Anam.Cli.dll','--experiment','6f','--phase',stage,'--seed',String(seed),'--report',out],{encoding:'utf8',timeout:200000,maxBuffer:4*1024*1024,windowsHide:true});
 fs.writeFileSync(out.replace('-results.json','-console.txt'),r.stdout+'\n'+r.stderr);
 if(r.error||r.status!==0){console.error(r.error||r.stdout+'\n'+r.stderr);throw Error(`ENGINEERING_STOP ${stage}/${pass}/${seed}, exit=${r.status}`);}
 const data=JSON.parse(fs.readFileSync(out));if(data.Status!=='COMPLETED')throw Error('Incomplete batch');
 const trace=out.replace('-results.json','-traces.json.gz');
 if(sha(trace)!==data.TraceSha256)throw Error('Trace mismatch');
 if(pass===2){const original=trace.replace('pass2','pass1');if(sha(original)!==sha(trace))throw Error('Independent full reproduction differs');verified.push({Seed:seed,Sha256:sha(trace)});}
 console.log(`${stage} pass=${pass} seed=${seed} cases=${data.Cases.length} cpuMs=${data.CpuMilliseconds} peakMiB=${(data.PeakWorkingSetBytes/1048576).toFixed(1)} verified`);
}
fs.writeFileSync(dir+'/'+stage+'-verified.json',JSON.stringify(verified,null,2));
