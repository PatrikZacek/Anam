'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib'),readline=require('readline'),{once}=require('events');
const {conditions,spec,events}=require('./protocol008c2.cjs'),statistics=require('./statistics008c2.cjs');
function hash(p){const h=crypto.createHash('sha256'),b=Buffer.alloc(65536),fd=fs.openSync(p,'r');try{let n;while(n=fs.readSync(fd,b,0,b.length,null))h.update(b.subarray(0,n));}finally{fs.closeSync(fd);}return h.digest('hex');}
function assert(x,m){if(!x)throw Error(m);}
const read=p=>JSON.parse(fs.readFileSync(p));
async function verifyTrace(file,result){
 const sums={},totals=[0,0,0,0],mechanism={changedCommits:0,owners:{},synapseRequests:0,changedSynapseOperations:0,modifiedOperandExecutions:0,fastRamChangedBytes:0,configurationChangedBytes:0};let training=0;
 for await(const line of readline.createInterface({input:fs.createReadStream(file).pipe(zlib.createGunzip())})){
  const r=JSON.parse(line),category=r.category||r.result?.category||(r.kind==='case-end'?'endpoint':null);assert(category,'Missing category');
  const audit=r.audit||[];const delta=[r.Deliveries||0,r.Work||0,audit.length,1];sums[category]??=[0,0,0,0];for(let k=0;k<4;k++){sums[category][k]+=delta[k];totals[k]+=delta[k];}
  if(r.kind==='advance'&&r.category==='live'&&r.label==='training'){
   const start=r.inputs.find(e=>e.Port===6).Tick-1-(spec(result.index,result.development).family>=2?(spec(result.index,result.development).seed>>>((r.point-1)%8*2))&3:0);
   assert(JSON.stringify(r.inputs)===JSON.stringify(events(spec(result.index,result.development),start,r.stage,r.point-1,result.condition==='SHUFFLED')),'Independent schedule generation mismatch');training++;
  }
  if(result.condition!=='FSM'){
   assert(delta[0]===audit.filter(a=>a.Operation==='local-before').length,'Delivery ledger mismatch');
   assert(delta[1]===audit.filter(a=>a.Operation==='instruction').length,'Instruction ledger mismatch');
   const beforeRam={};for(const a of audit){
    if(a.Operation==='commit'&&a.Success&&a.Before!==a.After){mechanism.changedCommits++;mechanism.owners[a.Actor]=(mechanism.owners[a.Actor]||0)+1;assert(a.Origin==='Neuron'&&a.Actor===a.Target,'Mutation provenance');}
    if(a.Operation?.startsWith('link-')&&a.Origin==='Neuron')mechanism.synapseRequests++;
    if(a.Operation?.startsWith('link-')&&a.Origin==='Neuron'&&a.Success&&a.Before!==a.After)mechanism.changedSynapseOperations++;
    if(a.Operation==='local-before'&&(a.Actor===3||a.Actor===4))beforeRam[a.Actor]=Buffer.from(a.Before,'hex');
    if(a.Operation==='local-after'&&beforeRam[a.Actor]){const b=beforeRam[a.Actor],after=Buffer.from(a.After,'hex');for(let i=0;i<4;i++)if(b[i]!==after[i])mechanism.fastRamChangedBytes++;if(result.condition==='DATA')for(let i=4;i<6;i++)if(b[i]!==after[i])mechanism.configurationChangedBytes++;}
    if(['SC','SSC','SHUFFLED'].includes(result.condition)&&a.Operation==='instruction'&&a.Actor>=3&&a.Actor<=4&&(a.InstructionOffset===3||a.InstructionOffset===6)&&typeof a.Detail==='string'){
     const registers=Buffer.from(a.Detail,'hex');if(registers.length===8&&registers[a.InstructionOffset===3?5:6]===1)mechanism.modifiedOperandExecutions++;
    }
   }
  } else {assert(delta[0]===audit.length,'FSM delivery ledger mismatch');assert(delta[1]===audit.filter(a=>a.accepted).length,'FSM transition ledger mismatch');}
 }
 assert(training===40,'Training completeness');assert(JSON.stringify(totals)===JSON.stringify(result.total),'Whole-case ledger mismatch');for(const [c,row]of Object.entries(sums))assert(JSON.stringify(row)===JSON.stringify(result.categories[c]),'Category mismatch '+c);return mechanism;
}
async function main(){
 const [directory,out,mode='scientific']=process.argv.slice(2),engineering=mode==='engineering';if(!directory||!out||fs.existsSync(out))throw Error('Fresh output directory required');fs.mkdirSync(out,{recursive:true});
 const cases=[],replays=[],resources=[];const traces=fs.createWriteStream(out+'/traces.jsonl.gz',{flags:'wx'}),raw=zlib.createGzip();const rawOutput=fs.createWriteStream(out+'/case-results.jsonl.gz',{flags:'wx'});raw.pipe(rawOutput);
 for(let index=0;index<(engineering?4:40);index++)for(const condition of conditions){
  const prefix=directory+`/h${index}-${condition}`,p=prefix+'-primary',r=prefix+'-replay',result=read(p+'/results.json');
  assert(result.status==='COMPLETE'&&result.development===engineering,'Technical case failure');assert(result.probes===288&&result.opportunities===40&&result.diagnosticOpportunities===32,'Missing operations');
  for(const name of ['results.json','traces.jsonl.gz']){const a=hash(p+'/'+name),b=hash(r+'/'+name);assert(a===b,'Exact replay failure');replays.push({index,condition,name,sha256:a});}
  for(const phase of ['primary','replay']){const resource=read(prefix+'-'+phase+'.resources.json');assert(resource.status==='PASS'&&resource.exitCode===0&&resource.samples>0&&resource.conservativeSumWithWatchdogLifetimePeakBytes<=536870912,'Resource noncompliance');resources.push({index,condition,phase,...resource});}
  const mechanism=await verifyTrace(p+'/traces.jsonl.gz',result);
  const endpoints=engineering?null:Object.fromEntries(['A','B','C','D','E','F'].map(stage=>[stage,{all:statistics.score(result.observations,stage),A:statistics.score(result.observations,stage,1),B:statistics.score(result.observations,stage,2)}]));
  cases.push({index,condition,seed:result.seed,family:result.family,total:result.total,categories:result.categories,workUnit:result.workUnit,endpoints,mechanism,
   trajectory:result.observations.filter(o=>o.category==='trajectory'),diagnostics:result.observations.filter(o=>o.category==='causal'||o.category==='robustness')});
  if(!raw.write(JSON.stringify(result)+'\n'))await once(raw,'drain');
  for await(const chunk of fs.createReadStream(p+'/traces.jsonl.gz'))if(!traces.write(chunk))await once(traces,'drain');
 }
 traces.end();raw.end();await Promise.all([once(traces,'finish'),once(rawOutput,'finish')]);
 const analysis=engineering?{status:'ENGINEERING_PREFLIGHT_PASS',confirmatory:false}:statistics.analyze(cases);
 if(!engineering){
  analysis.representations={};for(const other of ['DATA','SSC','FSM']){let different=0,trajectory=0,robustness=0;for(let i=0;i<40;i++){const a=cases.find(c=>c.index===i&&c.condition==='SC'),b=cases.find(c=>c.index===i&&c.condition===other);if(JSON.stringify(a.endpoints)!==JSON.stringify(b.endpoints))different++;if(JSON.stringify(a.trajectory)!==JSON.stringify(b.trajectory))trajectory++;const pick=c=>c.diagnostics.filter(o=>o.category==='robustness'&&o.intervention==='distractor');if(JSON.stringify(pick(a))!==JSON.stringify(pick(b)))robustness++;}analysis.representations[other]={differentEndpointHistories:different,differentTrajectoryHistories:trajectory,differentTimingRobustnessHistories:robustness};}
  analysis.diagnosticSummaries=[];for(const condition of conditions){const os=cases.filter(c=>c.condition===condition).flatMap(c=>c.diagnostics);const keys=[...new Set(os.map(o=>o.stage+'/'+o.intervention))].sort();for(const key of keys){const x=os.filter(o=>o.stage+'/'+o.intervention===key),p=x.filter(o=>o.expected),n=x.filter(o=>!o.expected);analysis.diagnosticSummaries.push({condition,key,n:x.length,balancedAccuracy:.5*(p.filter(o=>o.response==='positive').length/p.length+n.filter(o=>o.response==='none').length/n.length),late:x.filter(o=>o.response==='late').length,invalid:x.filter(o=>o.response==='invalid').length});}}
 }
 fs.writeFileSync(out+'/results.json',JSON.stringify({version:'008C2-v1',status:engineering?'ENGINEERING_PREFLIGHT_PASS':'COMPLETE',cases,replays},null,2),{flag:'wx'});
 fs.writeFileSync(out+'/analysis.json',JSON.stringify(analysis,null,2),{flag:'wx'});
 fs.writeFileSync(out+'/resources.json',JSON.stringify({maxSampled:Math.max(...resources.map(r=>r.sumPeakSampledBytes)),maxConservative:Math.max(...resources.map(r=>r.conservativeSumWithWatchdogLifetimePeakBytes)),records:resources},null,2),{flag:'wx'});
 console.log(JSON.stringify({status:engineering?'ENGINEERING_PREFLIGHT_PASS':'COMPLETE',cases:cases.length,functionalPass:analysis.functionalPass??null}));
}
if(require.main===module)main().catch(e=>{console.error(e);process.exitCode=1;});
module.exports={hash,verifyTrace};
