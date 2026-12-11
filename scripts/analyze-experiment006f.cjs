// Offline analysis only. Never supplies candidate programs or choices to a learner.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib');
const hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
function hashFile(p){const h=crypto.createHash('sha256'),fd=fs.openSync(p,'r'),buf=Buffer.alloc(1024*1024);let n;while((n=fs.readSync(fd,buf,0,buf.length,null)))h.update(buf.subarray(0,n));fs.closeSync(fd);return h.digest('hex').toUpperCase();}
const freeze=JSON.parse(fs.readFileSync('docs/Experiment-006F-freeze.json'));
const names={8:'AND',14:'OR',6:'XOR',9:'XNOR',7:'NAND',1:'NOR',11:'Implication',13:'Reverse implication'};
const dir='results/006f';
const cases=[],batches=[],paths=[];
for(const study of ['primary','controlled','transfer'])
for(const seed of study==='transfer'?freeze.SecondarySeeds:freeze.PrimarySeeds){
 const file=`${dir}/${study}-pass1-${seed}-results.json`;
 if(!fs.existsSync(file))continue;
 const b=JSON.parse(fs.readFileSync(file));
 batches.push({Study:study,Seed:seed,Status:b.Status,Error:b.Error,CpuMilliseconds:b.CpuMilliseconds,PeakWorkingSetBytes:b.PeakWorkingSetBytes,TraceSha256:b.TraceSha256});
 paths.push(file.replace('-results.json','-traces.json.gz'));
 for(const c of b.Cases){
  if(c.Metadata.Strategy==='systematic')c.Metadata.Retention='none';
  const rows=c.Audit.CandidateArchiveTransitions;
  const bytes=c.Audit.ArchiveBytes;
  c.Archive={PeakOccupancy:Math.max(0,...rows.map(r=>r.ArchiveAfter.length)),Evictions:c.Audit.Evictions,
   MeanOccupancy:rows.length?rows.reduce((a,r)=>a+r.ArchiveAfter.length,0)/rows.length:0,
   MeanOccupiedArchiveBytes:rows.length?16*rows.reduce((a,r)=>a+r.ArchiveAfter.length,0)/rows.length:0,
   EqualFitnessDistinctEpisodes:rows.filter(r=>r.EqualFitnessDistinctBehavior).length,
   MeanRetainedBehaviorCount:rows.length?rows.reduce((a,r)=>a+r.RetainedDistinctBehaviors,0)/rows.length:0,
   RepeatedParentSelections:Object.values(c.Audit.ParentSelections).reduce((a,n)=>a+Math.max(0,n-1),0),
   DiscoveriesPerArchiveByte:bytes?(c.Summary.Passed?1:0)/bytes:null,
   UniqueBehaviorsPerArchiveByte:bytes?c.Summary.Metrics.DistinctBehaviors/bytes:null,
   ReservedArchiveBytes:bytes,PhysicalRamBytes:8*256,LearnerCodeBytes:c.Analysis.LearnerCodeBytes};
  delete c.Audit.CandidateArchiveTransitions;
  c.Censored=!c.Summary.Passed;
  c.EvaluationsToSolution=c.Summary.Passed?c.Audit.EvaluationsToInstalledSolution:null;
  c.VmInstructionsToSolution=c.Summary.Passed?c.Analysis.VmInstructionsToSolution:null;
  c.Analysis.FirstPerfectTrainingCandidateEvaluation=c.Analysis.EvaluationsToSolution;
  c.Analysis.EvaluationsToSolution=c.EvaluationsToSolution;
  c.Analysis.VmInstructionsToSolution=c.VmInstructionsToSolution;
  c.Analysis.ArchiveBytes=bytes;c.Analysis.ArchiveCapacity=bytes/16;
  c.Audit.SelfDonationFrequency=c.Analysis.RecombinationAttempts?c.Audit.SelfDonation/c.Analysis.RecombinationAttempts:null;
  c.Audit.ParentUsefulnessRate=c.Analysis.RecombinationAttempts?c.Audit.ImprovedRecombinationChildren/c.Analysis.RecombinationAttempts:null;
  // Retain concise success evidence; complete snapshots remain in the compressed trace.
  c.SuccessfulPrograms=c.SuccessfulPrograms.map(a=>({Number:a.Number,Author:a.Author,CandidateHex:a.CandidateHex,CandidateSha256:a.CandidateSha256,
   TrainingScore:a.TrainingScore,Committed:a.Committed,ExecutionValid:a.ExecutionValid,ConstructionBeginOffset:a.InstructionOffset}));
  cases.push(c);
 }
}
const main=cases.filter(c=>!c.Metadata.IsCausalControl),primary=main.filter(c=>c.Metadata.Study==='primary');
const cfg=c=>c.Metadata.Strategy+'/'+c.Metadata.Condition+'/'+c.Metadata.Retention;
function aggregate(list){return {Runs:list.length,Solved:list.filter(c=>c.Summary.Passed).length,
 SuccessProportion:list.length?list.filter(c=>c.Summary.Passed).length/list.length:null,
 GenuineCompositions:list.reduce((a,c)=>a+c.Audit.GenuineCompositionCandidates.length,0),
 GenuineTaskSeedInstances:new Set(list.filter(c=>c.Audit.GenuineCompositionCandidates.length).map(c=>c.Metadata.Seed+'/'+c.Metadata.Mask)).size,
 UniqueGenuineProgramHashes:[...new Set(list.filter(c=>c.Audit.GenuineCompositionCandidates.length).flatMap(c=>c.SuccessfulPrograms.map(p=>p.CandidateSha256)))],
 GenuineSeeds:[...new Set(list.filter(c=>c.Audit.GenuineCompositionCandidates.length).map(c=>c.Metadata.Seed))],
 GenuineFunctions:[...new Set(list.filter(c=>c.Audit.GenuineCompositionCandidates.length).map(c=>names[c.Metadata.Mask]))],
 RecombinationAttempts:list.reduce((a,c)=>a+c.Analysis.RecombinationAttempts,0),
 GloballyNovelRecombinations:list.reduce((a,c)=>a+c.Analysis.NovelRecombinations,0),
 SelfDonations:list.reduce((a,c)=>a+c.Audit.SelfDonation,0),
 Evaluations:list.reduce((a,c)=>a+c.Summary.Metrics.EvaluatedCandidates,0),
 VmInstructions:list.reduce((a,c)=>a+c.Summary.Metrics.VmInstructions,0),
 CpuMilliseconds:list.reduce((a,c)=>a+c.CpuMilliseconds,0),
 SolvedEvaluations:list.filter(c=>c.Summary.Passed).map(c=>c.EvaluationsToSolution),
 SolvedVmInstructions:list.filter(c=>c.Summary.Passed).map(c=>c.VmInstructionsToSolution)};}
const groups=[];
for(const study of ['primary','controlled','transfer']){
 const subset=main.filter(c=>c.Metadata.Study===study);
 for(const config of [...new Set(subset.map(cfg))]){
  const list=subset.filter(c=>cfg(c)===config);
  groups.push({Study:study,Configuration:config,Overall:aggregate(list),ByFunction:Object.fromEntries([...new Set(list.map(c=>c.Metadata.Mask))].map(m=>[names[m],aggregate(list.filter(c=>c.Metadata.Mask===m))]))});
 }
}
function holm(rows){const sorted=[...rows].sort((a,b)=>a.P-b.P);let prev=0;sorted.forEach((r,i)=>{r.HolmAdjustedP=Math.min(1,Math.max(prev,(rows.length-i)*r.P));prev=r.HolmAdjustedP;});}
function binomial(n,k){let term=2**(-n),sum=term;for(let i=1;i<=k;i++){term*= (n-i+1)/i;sum+=term;}return Math.min(1,2*sum);}
let state=0x006f;function rnd(){state^=state<<13;state^=state>>>17;state^=state<<5;return(state>>>0)/4294967296;}
const pairs=[],functionTests=[];
const policies=['systematic','novelty','reuse','semantic'];
for(let i=0;i<4;i++)for(let j=i+1;j<4;j++){
 const a=policies[i],b=policies[j];const differences=[];let winsA=0,winsB=0;
 for(const mask of [8,14,6,9]){
  let wa=0,wb=0,n=0;
  for(const seed of freeze.PrimarySeeds){
   const x=primary.find(c=>c.Metadata.Strategy===a&&c.Metadata.Mask===mask&&c.Metadata.Seed===seed);
   const y=primary.find(c=>c.Metadata.Strategy===b&&c.Metadata.Mask===mask&&c.Metadata.Seed===seed);
   if(!x||!y)continue;n++;if(x.Summary.Passed&&!y.Summary.Passed)wa++;if(!x.Summary.Passed&&y.Summary.Passed)wb++;
  }
  winsA+=wa;winsB+=wb;functionTests.push({A:a,B:b,Function:names[mask],N:n,AOnly:wa,BOnly:wb,P:binomial(wa+wb,Math.min(wa,wb))});
 }
 for(const seed of freeze.PrimarySeeds){
  const x=primary.filter(c=>c.Metadata.Seed===seed&&c.Metadata.Strategy===a),y=primary.filter(c=>c.Metadata.Seed===seed&&c.Metadata.Strategy===b);
  if(x.length!==4||y.length!==4)continue;
  differences.push(x.filter(c=>c.Summary.Passed).length-y.filter(c=>c.Summary.Passed).length);
 }
 const observed=Math.abs(differences.reduce((x,y)=>x+y,0));let extreme=0;
 for(let bits=0;bits<2**differences.length;bits++){
  let d=0;differences.forEach((v,k)=>d+=(bits&(1<<k))?v:-v);if(Math.abs(d)>=observed)extreme++;
 }
 const boot=[];
 if(differences.length)for(let r=0;r<10000;r++){let sum=0;for(let k=0;k<differences.length;k++)sum+=differences[Math.floor(rnd()*differences.length)];boot.push(sum/(4*differences.length));}
 boot.sort((a,b)=>a-b);
 pairs.push({A:a,B:b,N:4*differences.length,IndependentSeedClusters:differences.length,AOnly:winsA,BOnly:winsB,
  DifferenceAminusB:differences.length?differences.reduce((x,y)=>x+y,0)/(4*differences.length):null,
  ClusterBootstrap95:boot.length?[boot[Math.floor(.025*boot.length)],boot[Math.floor(.975*boot.length)]]:null,
  P:extreme/(2**differences.length),Method:'Exact seed-cluster paired swap permutation; percentile seed-cluster bootstrap'});
}
holm(pairs);holm(functionTests);
const controlledContrasts=[];
const controlledMain=main.filter(c=>c.Metadata.Study==='controlled');
const fullConfig='semantic/full/fifo-006e';
for(const otherConfig of [...new Set(controlledMain.map(cfg))].filter(s=>s!==fullConfig)){
 let fullOnly=0,otherOnly=0,both=0,neither=0;
 const differences=[];
 for(const seed of freeze.PrimarySeeds){let d=0,n=0;
  for(const mask of [8,14,6,9]){
   const a=controlledMain.find(c=>c.Metadata.Seed===seed&&c.Metadata.Mask===mask&&cfg(c)===fullConfig);
   const b=controlledMain.find(c=>c.Metadata.Seed===seed&&c.Metadata.Mask===mask&&cfg(c)===otherConfig);
   if(!a||!b)continue;n++;d+=(a.Summary.Passed?1:0)-(b.Summary.Passed?1:0);
   if(a.Summary.Passed&&b.Summary.Passed)both++;else if(a.Summary.Passed)fullOnly++;else if(b.Summary.Passed)otherOnly++;else neither++;
  }if(n===4)differences.push(d);
 }
 const boot=[];if(differences.length)for(let r=0;r<10000;r++){let d=0;for(let i=0;i<differences.length;i++)d+=differences[Math.floor(rnd()*differences.length)];boot.push(d/(4*differences.length));}boot.sort((a,b)=>a-b);
 controlledContrasts.push({Reference:fullConfig,Other:otherConfig,ReferenceOnly:fullOnly,OtherOnly:otherOnly,Both:both,Neither:neither,
  DifferenceReferenceMinusOther:differences.length?differences.reduce((a,b)=>a+b,0)/(4*differences.length):null,
  ExploratoryClusterBootstrap95:boot.length?[boot[250],boot[9750]]:null});
}
const coverage=[];
const informationMatchedRestartPairs=[];
for(const seed of freeze.PrimarySeeds)for(const mask of [8,14,6,9]){
 const a=controlledMain.find(c=>c.Metadata.Seed===seed&&c.Metadata.Mask===mask&&c.Metadata.Condition==='no-memory');
 const b=controlledMain.find(c=>c.Metadata.Seed===seed&&c.Metadata.Mask===mask&&c.Metadata.Condition==='aggregate-only');
 if(a&&b)informationMatchedRestartPairs.push({Seed:seed,Function:names[mask],IdenticalCandidates:JSON.stringify(a.CandidateHashes)===JSON.stringify(b.CandidateHashes),
  VmInstructionsWithObservations:a.Summary.Metrics.VmInstructions,VmInstructionsAggregateOnly:b.Summary.Metrics.VmInstructions});
}
for(const study of ['primary','controlled'])for(const seed of freeze.PrimarySeeds)for(const mask of [8,14,6,9]){
 const list=main.filter(c=>c.Metadata.Study===study&&c.Metadata.Seed===seed&&c.Metadata.Mask===mask);
 const base=list.find(c=>study==='primary'?c.Metadata.Strategy==='systematic':c.Metadata.Strategy==='semantic'&&c.Metadata.Condition==='full'&&c.Metadata.Retention==='fifo-006e');
 if(!base)continue;
 for(const other of list.filter(c=>c!==base)){
  const n=Math.min(base.CandidateHashes.length,other.CandidateHashes.length),idx=base.CandidateHashes.slice(0,n).findIndex((h,i)=>h!==other.CandidateHashes[i]);
  const a=new Set(base.CandidateHashes),b=new Set(other.CandidateHashes);
  coverage.push({Study:study,Seed:seed,Function:names[mask],A:cfg(base),B:cfg(other),CommonRandomSource:study==='controlled',
   FirstCandidateDivergence:idx<0?null:idx+1,ComparedEpisodes:n,UnequalStreamLengths:base.CandidateHashes.length!==other.CandidateHashes.length,
   SharedUniqueCandidates:[...a].filter(h=>b.has(h)).length,UniqueA:a.size,UniqueB:b.size});
 }
}
const replicated=aggregate(primary),controlled=aggregate(main.filter(c=>c.Metadata.Study==='controlled')),secondary=aggregate(main.filter(c=>c.Metadata.Study==='transfer'));
const expected={primary:192,controlled:384,transfer:192};
const completeness=Object.fromEntries(Object.entries(expected).map(([s,n])=>[s,{Expected:n,Completed:main.filter(c=>c.Metadata.Study===s).length,IndependentFullReplay:fs.existsSync(dir+'/'+s+'-verified.json')}]));
const complete=Object.values(completeness).every(x=>x.Expected===x.Completed&&x.IndependentFullReplay)&&batches.every(b=>b.Status==='COMPLETED');
const replayResources=[];
for(const b of batches){const p=`${dir}/${b.Study}-pass2-${b.Seed}-results.json`;if(fs.existsSync(p)){
 const r=JSON.parse(fs.readFileSync(p));replayResources.push({Study:b.Study,Seed:b.Seed,Status:r.Status,CpuMilliseconds:r.CpuMilliseconds,PeakWorkingSetBytes:r.PeakWorkingSetBytes,TraceSha256:r.TraceSha256});}}
const causalControls=cases.filter(c=>c.Metadata.IsCausalControl);
if(causalControls.some(c=>c.Summary.Metrics.Correct!==0))throw Error('Causal-control engineering gate requires review');
const outcomes={ENGINEERING_VALIDITY:complete?'VALID_FOR_EXECUTED_0_AND_2_ENTRY_CONDITIONS':'INCOMPLETE_OR_ENGINEERING_STOP',
 FUNCTIONAL_RECOMBINATION_REPLICATION:replicated.GenuineSeeds.length>=2?'MILESTONE_MET':'MILESTONE_NOT_MET',
 COMPARATIVE_SEARCH_ADVANTAGE:pairs.some(p=>p.HolmAdjustedP<.05&&p.A==='systematic'&&p.DifferenceAminusB<0)?'PRIMARY_PAIRED_EVIDENCE_PRESENT':'NOT_ESTABLISHED',
 CROSS_FUNCTION_ROBUSTNESS:replicated.GenuineSeeds.length>=2&&replicated.GenuineFunctions.length>=2?'PREDECLARED_MILESTONE_MET':'PREDECLARED_MILESTONE_NOT_MET',META_LEARNING:'NOT_DEMONSTRATED',
 EXPANDED_ARCHIVE_CAPACITY:'BLOCKED_4_AND_8_ENTRIES'};
function write(p,obj){if(fs.existsSync(p))throw Error('Refusing overwrite: '+p);fs.writeFileSync(p,JSON.stringify(obj,null,2));}
write('docs/Experiment-006F-results.json',{Version:'006F-v1',Outcomes:outcomes,Completeness:completeness,CausalControls:{Executed:causalControls.length,AllHeldOutZero:causalControls.every(c=>c.Summary.Metrics.Correct===0)},Primary:replicated,Controlled:controlled,Secondary:secondary,Groups:groups,Batches:batches,IndependentReplayResources:replayResources,Cases:cases});
write('docs/Experiment-006F-postrun-analysis.json',{Outcomes:outcomes,PrimaryPairedComparisons:pairs,PerFunctionExactPairedTests:functionTests,ControlledPairedContrasts:controlledContrasts,InformationMatchedRestartPairs:informationMatchedRestartPairs,CandidateCoverage:coverage,
 Notes:['Success is verified installation and held-out functional gate. Unsolved evaluation times are null and censored at 256.',
 'Aggregate uncertainty resamples seed clusters, preserving dependence across functions. Per-function exact tests are Holm adjusted across 24 comparisons.',
 'Primary policies retain original random-consumption differences. Controlled variants share reserved random opportunities; candidate trajectories may differ.',
 'Zero versus two entries only. Four/eight blocked; no optimal-size inference. Fresh-start secondary study; no carryover tested.']});
// Concatenated gzip members decompress to one valid JSON array of complete batch objects.
const output=fs.openSync('docs/Experiment-006F-traces.json.gz','wx');
fs.writeSync(output,zlib.gzipSync('[',{mtime:0}));
for(let i=0;i<paths.length;i++){if(i)fs.writeSync(output,zlib.gzipSync(',',{mtime:0}));fs.writeSync(output,fs.readFileSync(paths[i]));}
fs.writeSync(output,zlib.gzipSync(']',{mtime:0}));fs.closeSync(output);
const gzHash=hashFile('docs/Experiment-006F-traces.json.gz');
// The complete second execution must also reproduce the consolidated gzip bytes.
if(complete){const h=crypto.createHash('sha256');h.update(zlib.gzipSync('[',{mtime:0}));
 for(let i=0;i<paths.length;i++){if(i)h.update(zlib.gzipSync(',',{mtime:0}));const p=paths[i].replace('pass1','pass2');
  if(hashFile(p)!==hashFile(paths[i]))throw Error('Batch replay mismatch');const fd=fs.openSync(p,'r'),buf=Buffer.alloc(1024*1024);let n;while((n=fs.readSync(fd,buf,0,buf.length,null)))h.update(buf.subarray(0,n));fs.closeSync(fd);}
 h.update(zlib.gzipSync(']',{mtime:0}));if(h.digest('hex').toUpperCase()!==gzHash)throw Error('Consolidated replay mismatch');}
const status=Object.entries(outcomes).map(([a,b])=>`- **${a}: ${b}**`).join('\n');
const table=groups.map(g=>`| ${g.Study} | ${g.Configuration} | ${g.Overall.Solved}/${g.Overall.Runs} | ${g.Overall.GenuineCompositions} | ${g.Overall.RecombinationAttempts} | ${g.Overall.VmInstructions} |`).join('\n');
const byFunction=groups.filter(g=>g.Study==='primary').flatMap(g=>Object.entries(g.ByFunction).map(([f,v])=>`| ${f} | ${g.Configuration.split('/')[0]} | ${v.Solved}/${v.Runs} | ${v.GenuineCompositions} | ${v.GenuineSeeds.join(', ')||'—'} |`)).join('\n');
const bySeed=freeze.PrimarySeeds.flatMap(seed=>[8,14,6,9].map(mask=>{
 const row=policies.map(p=>{const c=primary.find(c=>c.Metadata.Seed===seed&&c.Metadata.Mask===mask&&c.Metadata.Strategy===p);return !c?'NOT RUN':c.Summary.Passed?`${c.EvaluationsToSolution} (${c.Audit.SolutionOrigin})`:'censored ≥256';});
 return `| ${seed} | ${names[mask]} | ${row.join(' | ')} |`;
})).join('\n');
const paired=pairs.map(p=>`| ${p.A} − ${p.B} | ${(p.DifferenceAminusB*100).toFixed(1)} pp | ${p.ClusterBootstrap95?.map(v=>(v*100).toFixed(1)).join(' to ')||'N/A'} | ${p.P.toFixed(4)} | ${p.HolmAdjustedP.toFixed(4)} |`).join('\n');
const controlledTable=controlledContrasts.map(p=>`| ${p.Other} | ${p.ReferenceOnly} | ${p.OtherOnly} | ${(100*p.DifferenceReferenceMinusOther).toFixed(1)} | ${p.ExploratoryClusterBootstrap95?.map(x=>(100*x).toFixed(1)).join(' to ')||'N/A'} |`).join('\n');
const memoryContrast=controlledContrasts.find(p=>p.Other==='semantic/no-memory/fifo-006e');
const retentionContrast=controlledContrasts.find(p=>p.Other==='semantic/full/fitness-diversity-v1');
const success=cases.filter(c=>!c.Metadata.IsCausalControl&&c.Audit.GenuineCompositionCandidates.length).map(c=>`| ${c.Metadata.Study} | ${names[c.Metadata.Mask]} | ${c.Metadata.Seed} | ${cfg(c)} | ${c.EvaluationsToSolution} | ${c.SuccessfulOrigins[0]?.Parent}/${c.SuccessfulOrigins[0]?.Donor} | ${c.SuccessfulOrigins[0]?.Cell} | ${c.Audit.DonorFragmentAblatedCorrect}/16 |`).join('\n');
const report=`# ANAM — Experiment 006F: Robustness of Compositional Synthesis

Date: 2026-11-05. Branch: experiment/006f-composition-robustness. Base: experiment/006e-semantic-synthesis. This study preserves original 006E evidence and separates replication, comparative performance and architectural limitations.

${status}

## Engineering audit and source preservation

The original solution built with zero warnings/errors and the full regression executable passed. Unchanged 006E was independently executed: all 91 learner cases, their fresh-machine exact replays and seven host baselines reproduced. The complete gzip SHA-256 matched E5B041A43BF20C03F2B19F7210354ACE7438E01AF9C428674634FCF57E824CF0. This verifies original candidate/parent identities, VM construction sites, training/held-out outputs, ablations, commits and freeze evidence without modifying old experiments. Requested discoveries reproduced at OR novelty/49003=50, OR systematic/17011=145, AND novelty/6107=129, XNOR reuse/6108=62. Original 183 manifest entries and 28 prior files passed integrity verification before work. The original frozen source is retained at the Git base; only additive CLI/test dispatch integration changes existing source files. Engine and Core source remain byte-identical.

006F engineering tests cover exact counter values through episode 256, bounds, feedback isolation, distinct retained observations, construction sites, retained-parent lineage, VM trial isolation, no-code/no-structure/no-feedback/teacher-only controls, empty-archive observation matching, systematic-bytecode compatibility and exact replay. Separate private grammar analysis verified all eight primary/secondary targets with 16/16 actual VM outputs; no witness bytes enter a learner.

## Memory feasibility

The actual staged frame occupies bytes 0–131. Two 16-byte descriptors occupy 132–163; response 171–182; lineage/structure 183–191; transaction descriptor 192–204; archive bookkeeping 205–208. Remaining counters, decoder temporaries and installed-best state are enumerated in preregistration. There are 28 unassigned bytes (30 only if reserved rejection counters are reclaimed). Four descriptors require 32 additional bytes and need repacking; eight require 96 extra, and frame plus archive already occupies 260 bytes. The VM limits RAM to 256, uses byte addresses/registers and byte transaction pointers/lengths. Enlarging arrays alone cannot provide addressability. A banked/wider contract would change shared VM and transaction semantics. This implementation therefore reports expanded capacity BLOCKED, rather than introducing that redesign or a host archive. Four-entry repacking was not implemented; it is not proved impossible. All executed conditions use identical 8×256-byte physical RAM. No optimum over the requested 0/2/4/8 capacities can be inferred.

## Frozen design and execution

The preregistered primary matrix is 4 original policies ×4 functions ×12 seeds =192 cases. Separate controlled study: 384 cases at capacity 0/2, with common indexed random slots and original FIFO versus generic fitness-and-diversity retention. Separate secondary study:192 fresh-start cases on NAND/NOR/implication/reverse implication, with independent seeds. Exact completion and independent reproduction status: ${JSON.stringify(completeness)}. Extra causal-control cases do not increase primary/factorial sample sizes.

Each case is capped at 256 attempts, counting invalids and duplicates; unsolved runs are censored. Each case compares a fresh exact replay. Each study is independently repeated in separate bounded processes, with matching compressed batch hashes. The consolidated trace SHA-256 is ${gzHash}. Timing and memory vary and are excluded from traces. Primary/controlled/secondary remain separate throughout.

## Results by configuration

| Study | Configuration | Solved | Genuine compositions | Recombination attempts | VM instructions |
| --- | --- | ---: | ---: | ---: | ---: |
${table}

Primary per-function replication:

| Function | Policy | Solved | Genuine compositions | Genuine seeds |
| --- | --- | ---: | ---: | --- |
${byFunction}

## Paired uncertainty

Differences are percentage points in solved fraction. Intervals resample twelve seed clusters, keeping each seed's four functions together. Exact aggregate permutation tests swap the paired policy labels for a whole seed cluster. Holm correction covers six primary comparisons. Per-function exact McNemar tests with Holm correction over 24 tests are in postrun-analysis JSON. These estimates describe the fixed Boolean task panel, not arbitrary computational tasks. Conditional solved evaluation/VM counts are reported per case, not used as uncensored averages.

| A − B | Difference | 95% cluster bootstrap interval (pp) | Exact p | Holm p |
| --- | ---: | --- | ---: | ---: |
${paired}

Separate controlled comparisons use counter-v1 semantic/full/FIFO as reference. Intervals are exploratory seed-cluster bootstrap intervals; these are not pooled into primary significance tests. A positive difference favors the reference.

| Other configuration | Reference-only solves | Other-only solves | Difference (pp) | Exploratory 95% interval (pp) |
| --- | ---: | ---: | ---: | --- |
${controlledTable}

## Composition provenance and controls

Genuine composition requires two different valid IDs already in the archive, exact donor-cell provenance, child behavior different from both parents, VM commit, training 4/4, held-out 16/16, replay, frozen Core and ablation degradation. Restart and substitution successes are separately classified. Self-donation remains in denominators but is never credited as meaningful composition. Full candidate bytes, hashes, origins, construction offsets, pre/post archives and observations are retained in traces. Globally new behavior is counted separately from difference from both parents.

| Study | Function | Seed | Configuration | Evaluation | Parent/donor IDs | Cell | Donor-restored ablation |
| --- | --- | ---: | --- | ---: | --- | ---: | ---: |
${success||'| — | No qualifying composition | — | — | — | — | — | — |'}

Every qualifying new recombination success triggers the relevant no-code/no-structure/no-feedback/teacher-only runs. These and computation/donor-fragment ablations are recorded per case. No-feedback can evaluate an uninstalled perfect candidate; only committed solutions count. No host candidate selection or post-freeze Core action is allowed.

## Randomness, archive behavior and efficiency

Primary A/B/C/D preserve original schedules and candidate generation. Their random-consumption confound is retained and disclosed. Controlled variants reserve seven VM-computed counter-indexed draws every episode. Domain, formula, slots and bias are preregistered; host code audits but never supplies candidates. Per-pair first divergence, candidate overlap, stream lengths and unique coverage are in postrun-analysis. Common random values do not ensure equal candidates once archive states differ.

Fitness-diversity keeps only distinct valid behavior, fills empty slots, and at capacity admits only strictly better fitness than the lowest slot (ties choose lower slot index). It preserves the global installed best separately. It can prevent useful equal/lower-fitness history from replacing entries. No tuning followed outcomes. Each case reports occupancy, evictions, equal-fitness distinct retention, repeated parent selection, self-donation, improvement of child over base parent, novelty/composition yields and archive bytes. Zero-byte efficiency is null. Additional information and VM work are not free advantages.

No-memory versus aggregate-only candidate streams matched in ${informationMatchedRestartPairs.filter(p=>p.IdenticalCandidates).length}/${informationMatchedRestartPairs.length} paired controlled instances. This checks the effect of exposing observations that the empty-archive learner does not use; their VM instruction costs remain separately recorded. Legacy Core installation descriptions retain their 006E wording in versioned variants; frozen compiled source/hash and explicit per-case RandomSource metadata identify the actual policy.

CPU and sampled memory costs are in results JSON for every case and batch. Pass-one total process CPU was ${(batches.reduce((a,b)=>a+b.CpuMilliseconds,0)/1000).toFixed(2)} seconds; maximum sampled process peak was ${(Math.max(0,...batches.map(b=>b.PeakWorkingSetBytes))/1048576).toFixed(1)} MiB. CPU includes mandatory verification replay and audit; VM learning-to-solution costs exclude held-out work. No GPU/model/API calls were used. Resource caps and 180-second batch cancellation remained fixed. Detailed records distinguish all attempted candidates from installed discoveries.

## Per-function and per-seed primary outcomes

Numbers are evaluation counts to verified installed solution; parenthesized values classify construction. Unsolved rows are censored, not successes at 256.

| Seed | Function | Systematic | Novelty | Reuse | Semantic |
| ---: | --- | --- | --- | --- | --- |
${bySeed}

## Scientific interpretation: Q1–Q6

Q1. Primary genuine functional recombination occurred in ${replicated.GenuineCompositions} runs, across ${replicated.GenuineSeeds.length} distinct fresh seeds and functions ${replicated.GenuineFunctions.join(', ')||'none'}. ${replicated.GenuineSeeds.length>=2?'This meets the preregistered recurrence milestone within this fixed synthesis substrate.':'The preregistered recurrence milestone was not met.'} Controlled and secondary counts are reported separately (${controlled.GenuineCompositions} and ${secondary.GenuineCompositions}); they do not enlarge the primary endpoint.

Q2. Retention and recombination change trajectories. In the common-random-source comparison, two-entry FIFO semantic search versus no memory had ${memoryContrast?.ReferenceOnly??'unavailable'} retention-only solves and ${memoryContrast?.OtherOnly??'unavailable'} no-memory-only solves; difference ${memoryContrast?(100*memoryContrast.DifferenceReferenceMinusOther).toFixed(1):'unavailable'} percentage points. The paired interval above shows uncertainty. This estimates the implemented retention strategy's effect under shared indexed opportunities; it cannot force matching coverage or remove differing feedback/work. FIFO versus fitness/diversity had ${retentionContrast?.ReferenceOnly??'unavailable'} versus ${retentionContrast?.OtherOnly??'unavailable'} exclusive solves. These findings support only the tested conditions, not a blanket memory benefit.

Q3. An optimal archive size is not established: only zero/two were executed, and 4/8 remain blocked. Replacement effects are separated at capacity two.

Q4. ${outcomes.COMPARATIVE_SEARCH_ADVANTAGE==='NOT_ESTABLISHED'?'No primary superiority over systematic search survives the preregistered aggregate paired inference.':'At least one primary policy comparison shows adjusted paired evidence versus systematic on this fixed panel; broader superiority is not implied.'} Candidate counts and virtual work must both be considered. Richer feedback remains a separate factor.

Q5. Cross-function genuine-composition milestone: ${outcomes.CROSS_FUNCTION_ROBUSTNESS}. Per-function and per-seed tables show its practical limits. Failures remain failures; no policies, seeds or budgets were repaired after freeze.

Q6. This establishes only the observed reliability within the current two-input Boolean grammar. It does not directly test arithmetic or a more complex algorithmic domain. ${replicated.GenuineSeeds.length>=2?'Stabilize the verified substrate and design a separately preregistered, representation-checked arithmetic/compositional study before any architecture expansion.':'Investigate archive retention, neutral/self recombination and seed-sensitive coverage before adding architectural complexity.'} Meta-learning is NOT DEMONSTRATED: developers authored the search strategies. No Rust migration, long-term memory subsystem or new processor design was attempted.

## Reproduction

From the repository root, build with dotnet build Anam.sln -m:1 and run dotnet run --project tests/Anam.Tests --no-build. The batch CLI is dotnet run --project src/Anam.Cli --no-build -- --experiment 6f --phase primary --provider reference --seed ${freeze.PrimarySeeds[0]} --report results/fresh-006f-results.json. Use phase controlled or transfer and the corresponding frozen seeds. Report paths must be new. The scripts/run-experiment006f.cjs orchestrator runs each complete study twice, refuses existing output, enforces external timeout and verifies batch hashes; run it in a fresh checkout/output directory to avoid overwriting preserved results. Run primary and controlled before transfer; transfer requires the primary verification marker. scripts/analyze-experiment006f.cjs derives reports from detached evidence only and refuses overwrites. Freeze/manifest SHA-256s define the exact source/configuration. Original 006E remains independently executable using its prior CLI.
`;
if(fs.existsSync('docs/Experiment-006F.md'))throw Error('Report exists');fs.writeFileSync('docs/Experiment-006F.md',report);
console.log(JSON.stringify({outcomes,completeness,primary:replicated,pairs},null,2));
