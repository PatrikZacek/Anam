'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib'),readline=require('readline');
const {pipeline}=require('stream/promises'),{once}=require('events');
const root='results/experiment-008-c1b',matrix=root+'/d200k';
const read=p=>JSON.parse(fs.readFileSync(p));
const write=(p,x)=>fs.writeFileSync(p,JSON.stringify(x,null,2),{flag:'wx'});
function hash(p){const h=crypto.createHash('sha256'),b=Buffer.alloc(65536),f=fs.openSync(p,'r');try{let n;while(n=fs.readSync(f,b,0,b.length,null))h.update(b.subarray(0,n));}finally{fs.closeSync(f);}return h.digest('hex');}
const artifact=p=>({path:p,sha256:hash(p),bytes:fs.statSync(p).size});
function assert(v,m){if(!v)throw Error(m);}
async function verifyTrace(file,expected){
 let key=null,total=null,categories=null,count=0;
 for await(const line of readline.createInterface({input:fs.createReadStream(file).pipe(zlib.createGunzip())})){
  const r=JSON.parse(line);
  if(key===null){assert(r.kind==='initial','No case root');key=r.condition+'/'+r.history;total=[0,0,0,0];categories={};}
  const category=r.category||(r.kind==='retention'?'live':r.kind==='case-end'?'endpoint':null);assert(category,'Missing category');
  const a=r.audit||[],delta=[a.filter(x=>x.Operation==='local-before').length,a.filter(x=>x.Operation==='instruction').length,a.length,1];
  categories[category]??=[0,0,0,0];for(let i=0;i<4;i++){total[i]+=delta[i];categories[category][i]+=delta[i];}
  if(r.kind==='case-end'){
   const e=expected.find(x=>x.condition+'/'+x.history===key);assert(e,'Unknown case');
   assert(JSON.stringify(total)===JSON.stringify(e.total),'Trace total mismatch '+key);
   assert(JSON.stringify(total)===JSON.stringify(r.total),'Case-end total mismatch '+key);
   for(const c of Object.keys(categories))assert(JSON.stringify(categories[c])===JSON.stringify(e.categories[c]),'Category mismatch '+key+'/'+c);
   assert(Object.keys(categories).length===Object.keys(e.categories).length,'Category omission');
   count++;key=null;
  }
 }
 assert(key===null&&count===expected.length,'Incomplete trace');return count;
}
async function main(){
 const preserved=read('docs/Experiment-008-C1B-preimages.json').map(x=>({...x,actual:hash(x.path)}));
 assert(preserved.every(x=>x.sha256===x.actual),'Historical preimage changed');
 const inputs=read('docs/Experiment-008-C1B-validation-inputs.json');for(const x of inputs.inputs)assert(hash(x.path)===x.sha256,'Validation input changed '+x.path);
 const cases=[],replays=[];let verified=0;
 const combined=fs.createWriteStream('docs/Experiment-008-C1B-traces.jsonl.gz',{flags:'wx'});
 for(let h=0;h<4;h++){
  const p=matrix+`/h${h}-primary`,r=matrix+`/h${h}-replay`,data=read(p+'/results.json');
  assert(data.status==='PASS'&&data.confirmatory===false,'Incomplete engineering history');
  for(const name of ['results.json','traces.jsonl.gz']){const first=hash(p+'/'+name),second=hash(r+'/'+name);assert(first===second,'Replay differs');replays.push({history:h,name,sha256:first});}
  for(const c of data.results){assert(c.status==='PASS'&&c.opportunities===40&&c.probes===288,'Incomplete workload');assert(c.auditLimit===200000,'Wrong profile');assert(c.total[0]<=8192&&c.total[1]<=2000000&&c.total[2]+c.total[3]<=200000,'Budget violation');cases.push(c);}
  verified+=await verifyTrace(p+'/traces.jsonl.gz',data.results);
  for await(const chunk of fs.createReadStream(p+'/traces.jsonl.gz'))if(!combined.write(chunk))await once(combined,'drain');
 }
 combined.end();await once(combined,'finish');
 const resources=[];
 function collect(dir){for(const e of fs.readdirSync(dir,{withFileTypes:true})){const p=dir+'/'+e.name;if(e.isDirectory())collect(p);else if(e.name.endsWith('.resources.json'))resources.push({...artifact(p),measurement:read(p)});}}collect(root);
 assert(resources.every(r=>r.measurement.status==='PASS'&&r.measurement.samples>0),'Resource monitoring failure');
 const allowedNonzero=['original-profile.resources.json','old-gate.resources.json'];
 assert(resources.every(r=>r.measurement.exitCode===0||allowedNonzero.includes(path.basename(r.path))),'Unexpected worker failure');
 const runtime=resources.filter(r=>!path.basename(r.path).startsWith('build'));
 assert(runtime.every(r=>r.measurement.conservativeSumWithWatchdogLifetimePeakBytes<=536870912),'Runtime ceiling');
 const fixture=read(root+'/fixtures-final/results.json');assert(fixture.status==='PASS','Fixtures');
 assert(hash(root+'/fixtures-final/traces.jsonl.gz')===hash(root+'/fixtures-replay/traces.jsonl.gz'),'Fixture replay');
 assert(hash(root+'/old-mechanics/traces.jsonl.gz')===hash('docs/Experiment-008-C1-traces.jsonl.gz'),'Old mechanics changed');
 assert(hash(root+'/old-gate/results.json')===hash('results/experiment-008-c1/gate/results.json'),'Old failure changed');
 const summary=cases.map(c=>({condition:c.condition,history:c.history,status:c.status,opportunities:c.opportunities,probes:c.probes,total:c.total,categories:c.categories,auditTotal:c.total[2]+c.total[3]}));
 write('docs/Experiment-008-C1B-results.json',{version:'008C1B-v1',status:'008_C1B_DIAGNOSTIC_FEASIBILITY_PASS',profile:'008C1B-D200K',C2:'NOT_RUN_NOT_AUTHORIZED',
  originalC1:'C1_FAIL_PRESERVED',originalProfilePreflight:read(root+'/original-profile/results.json').results.map(c=>({condition:c.condition,history:c.history,status:c.status,total:c.total,probes:c.probes})),
  units:['deliveries','VM instructions','VM audit records','extra evidence records'],cases:summary,replays,independentlyRecountedCases:verified,
  fixtures:fixture.results,unchangedPreimages:preserved.length,oldMechanicsTrace:hash(root+'/old-mechanics/traces.jsonl.gz'),oldFailureResult:hash(root+'/old-gate/results.json'),
  limitations:['Engineering development histories only; no accuracy-based success criterion.','No 008-C standalone FSM scientific implementation or 40-history matrix was executed.','Sampled working sets are not an OS allocation cap.','Trajectory resolution is two opportunities; no unobserved convergence time may be inferred.']});
 write('docs/Experiment-008-C1B-resources.json',{profile:'008C1B-D200K',perCase:{deliveries:8192,instructions:2000000,audit:200000},perVmAudit:100000,processSumLimitBytes:536870912,
  maxRuntimeSampledBytes:Math.max(...runtime.map(r=>r.measurement.sumPeakSampledBytes)),maxRuntimeConservativeBytes:Math.max(...runtime.map(r=>r.measurement.conservativeSumWithWatchdogLifetimePeakBytes)),
  maxBuildSampledBytes:Math.max(...resources.filter(r=>path.basename(r.path).startsWith('build')).map(r=>r.measurement.sumPeakSampledBytes)),
  measurements:resources,prospectiveEnvelope:read(root+'/original-cost-envelope.json'),processCpu:'NOT_MEASURED; wall time is separately recorded',scope:'One worker plus invoking PowerShell orchestrator/watchdog; no child/helper process in workers. Compiler descendants counted separately.'});
 write('docs/Experiment-008-C1B-preservation.json',{preserved,replays,verifiedTraceLedgers:verified});
 const sources=new Set(read('docs/Experiment-008-C1-source-manifest.json').source.map(x=>x.path));
 for(const x of inputs.inputs)if(!x.path.includes('/bin/'))sources.add(x.path);
 sources.add('scripts/finalize008c1b.cjs');
 const source=[...sources].sort().map(artifact),gz=zlib.createGzip(),finished=pipeline(gz,fs.createWriteStream('docs/Experiment-008-C1B-source.jsonl.gz',{flags:'wx'}));
 for(const s of source){assert(s.bytes<8*1024*1024,'Oversize source');if(!gz.write(JSON.stringify({...s,contentBase64:fs.readFileSync(s.path).toString('base64')})+'\n'))await once(gz,'drain');}gz.end();await finished;
 write('docs/Experiment-008-C1B-source-manifest.json',{source,bundle:artifact('docs/Experiment-008-C1B-source.jsonl.gz'),validationInputs:artifact('docs/Experiment-008-C1B-validation-inputs.json')});
 const maxAudit=Math.max(...summary.map(c=>c.auditTotal)),maxDeliveries=Math.max(...summary.map(c=>c.total[0])),maxInstructions=Math.max(...summary.map(c=>c.total[1]));
 const groupRows=['S0','SC','SSC','DATA','SHUFFLED'].map(condition=>{const cs=summary.filter(c=>c.condition===condition);return `| ${condition} | ${Math.max(...cs.map(c=>c.auditTotal))} | ${Math.max(...cs.map(c=>c.total[1]))} | ${Math.max(...cs.map(c=>c.total[0]))} |`;}).join('\n');
 const categoryRows=['live','trajectory','endpoint','causal','robustness'].map(cat=>`| ${cat} | ${Math.max(...summary.map(c=>c.categories[cat][2]+c.categories[cat][3]))} | ${Math.max(...summary.map(c=>c.categories[cat][1]))} | ${Math.max(...summary.map(c=>c.categories[cat][0]))} |`).join('\n');
 const report=`# Experiment 008-C1B — diagnostic feasibility\n\n**008_C1B_DIAGNOSTIC_FEASIBILITY_PASS, under the new opt-in 008C1B-D200K aggregate diagnostic profile. C2_NOT_RUN.** This is not a retrospective pass of C1 and not scientific confirmation of contextual learning.\n\n## What changed\n\nOnly new diagnostic/source/test files were added. Original neuron programs, learning rule, context representation, topology, ISA, RAM, network factory and historical test sources are unchanged. All ${preserved.length} pre-existing file hashes, including uncommitted C1 work, match. No reset, stash, clean or commit. Branch: experiment/008c1b-diagnostic-budget.\n\nProbes end after both context and eligibility expire and all possible cue-triggered output has drained (default 16 ticks instead of 40). Short/full equivalence passed 128 pairs across representations, phases, gaps and reveal boundaries; seven classification cases retain valid, absent, late and invalid/ambiguous responses. No relevant mutation/output exists in the discarded quiet tail for these fixtures. Full training episodes remain 40 ticks. The optimization is specific to the unchanged program; a changed neural program requires new timing validation.\n\nTrajectory grids are at opportunities 2,4,6 and 8, with the last shared with the stage endpoint. Resolution is two opportunities rather than one. No exact earlier convergence may be inferred. All live and clone work, initialization audit and evidence wrappers are charged to a single case ledger. Streaming limits memory residency and does not reduce counted audit events.\n\n## Complete workload\n\n20 development cases: four non-confirmatory histories × S0/SC/SSC/DATA/SHUFFLED. Each completed all 40 live opportunities, 32 detached diagnostic training opportunities, and 288 probes. The main instance continuously passes through A/B/C/D/E/F, including retention and B-only developmental reversal. One stress history deliberately uses all-positive outcomes to exercise output work, not to establish reversal accuracy.\n\n60 intermediate trajectory probes; 24 stage endpoint probes; 80 causal probes after B/E; 96 phase/gap/distractor probes after D/E; 12 physical-swap/reorder/semantic-rename probes; 16 recovery/fresh/relearning/removed-outcome probes. Fixed extra branches cover eight retained recovery and eight matched fresh recovery opportunities, eight physical-swap relearning opportunities and eight removed-outcome opportunities. None extends the live learner's training.\n\nProgram/configuration/synapse reset, context/cue/output path cuts, single-owner removal, missing context/cue and snapshot restore are all exercised. S0 supplies frozen-plasticity exposure. Semantic ID rename leaves physical interfaces unchanged and is not a physical-neuron renumbering test. SHUFFLED moves actual outcomes outside eligibility with matched counts and amplitudes; it does not claim preservation of every inter-event interval. Fingerprints before/after every probe and detached training block verify that diagnostics never alter their source. Evaluations are not passed to neurons or used to choose training.\n\n## Full cost and audit profile\n\n| Representation | Maximum audit + evidence | Maximum instructions | Maximum deliveries |\n|---|---:|---:|---:|\n${groupRows}\n\n| Category | Maximum audit + evidence | Maximum instructions | Maximum deliveries |\n|---|---:|---:|---:|\n${categoryRows}\n\nCategory maxima can occur in different cases and must not be summed as one observed case. Exact paired category vectors and totals are in results.json. The maximum complete case audit is **${maxAudit}**, instructions **${maxInstructions}**, deliveries **${maxDeliveries}**. An independent streaming analysis reconstructed all 20 primary ledgers from every trace's actual VM instruction/delivery/audit records and evidence wrappers; every category and total agrees.\n\nThe original 100,000 aggregate profile failed all 20 cases and is preserved. Before the new validation, operation counts and measured maxima gave a conservative extrapolation of 159,154 audit/evidence records; D200K supplies 25.66% reserve above that estimate. Only aggregate diagnostic audit changes from 100,000 to 200,000. Individual VM audit stays 100,000; case delivery/instruction limits stay 8,192 / 2,000,000; all program, queue, commit and activation bounds are unchanged. No audit was disabled, truncated or discarded.\n\n## Replay, resources and historical reproduction\n\nAll four histories have independent-process replay with exact results and gzip trace hashes (20 case pairs). Histories are separate workers; each whole case has one uninterrupted cumulative ledger, so process boundaries cannot reset its allowance. One sequential PowerShell process serves as orchestrator and watchdog; each worker spawns no helpers. All measured process-sum peaks and individual sidecars are in resources.json; compilation is separately measured with compiler descendants under 2 GiB. Runtime limit remains 512 MiB. Sampling is not an OS-enforced hard cap. CPU seconds were not measured by the inherited monitor and are not substituted with wall time.\n\nThe unchanged original C1 mechanics trace matches exactly, and the unchanged original failed gate again gives 100,451 audit records with the same deterministic result hash. Window-fixture results/traces also replay exactly. Old failure artifacts and reports are not rewritten.\n\n## Interpretation and remaining C2 work\n\nThis pass establishes engineering feasibility of the declared complete VM diagnostic protocol under D200K. It establishes no new learning performance, code-versus-data advantage, synaptic benefit, multi-neuron necessity, autonomous rule discovery, meta-learning or topology discovery. A standalone conventional FSM scientific comparator is not implemented or validated by C1B. It must receive a separate explicit cost ledger and preflight before C2 freeze; it cannot inherit a claim of scientific readiness from this VM-resource result.\n\nAn updated C2 preregistration **draft**, including two-opportunity measurement resolution and D200K, accompanies this report. No confirmatory seeds were executed, no scientific freeze commit was created, and C2 remains unauthorized.\n`;
 fs.writeFileSync('docs/Experiment-008-C1B-report.md',report,{flag:'wx'});
 console.log(JSON.stringify({status:'008_C1B_DIAGNOSTIC_FEASIBILITY_PASS',cases:cases.length,maxAudit,maxInstructions,maxDeliveries,preserved:preserved.length}));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
