// Reporting only. Does not edit frozen analysis, policy, seeds, thresholds or case traces.
const fs=require('fs'),path=require('path'),zlib=require('zlib'),cp=require('child_process'),{Readable}=require('stream'),{pipeline}=require('stream/promises');
const {root,sha,historical}=require('./verify-experiment007g-streaming.cjs');
const {auditConstruction}=require('./audit-experiment007g-construction.cjs');
async function main(){
 const started=process.cpuUsage(),input=path.resolve(process.argv[2]),analysisDirectory=path.resolve(process.argv[3]);
 const raw=JSON.parse(fs.readFileSync(path.join(input,'results.json'))),analyzed=JSON.parse(fs.readFileSync(path.join(analysisDirectory,'analysis.json')));
 const deviation=JSON.parse(fs.readFileSync(path.join(root,'results/007g-resource-deviation.json')));
 if(raw.Cases.length!==108||analyzed.Cases.length!==108||raw.Cases.some(x=>x.Failure||x.TraceSha256!==x.Independent.TraceSha256))throw Error('Incomplete or unverified matrix');
 const freeze=JSON.parse(fs.readFileSync(path.join(root,'docs/Experiment-007-G-freeze.json')));
 for(const x of [...freeze.Sources,...freeze.Binaries])if(sha(path.join(root,x.Path))!==x.Sha256)throw Error('Frozen input changed '+x.Path);
 const preservation=historical();const a=analyzed.Analysis,details=[],reporting=[];
 const names=['Experiment-007-G.md','Experiment-007-G-results.json','Experiment-007-G-analysis.json','Experiment-007-G-traces.json.gz','Experiment-007-G-engine.patch','Experiment-007-G-manifest.json'];
 for(const n of names)if(fs.existsSync(path.join(root,'docs',n)))throw Error('Refusing existing artifact '+n);
 let patch='';for(const name of ['CircuitTrialLimits.cs','CircuitAttempt.cs','NeuralMachine.CircuitTrials.cs']){
  const p=cp.spawnSync('git',['diff','--no-index','--',`docs/Experiment-007-G-preserved/${name}`,`src/Anam.Engine/${name}`],{cwd:root,encoding:'utf8',windowsHide:true});
  if(p.status!==1)throw Error('Expected isolated engine extension diff');patch+=p.stdout.replaceAll(`a/docs/Experiment-007-G-preserved/${name}`,`a/src/Anam.Engine/${name}`);
 }
 fs.writeFileSync(path.join(root,'docs/Experiment-007-G-engine.patch'),patch,{flag:'wx'});
 for(const r of analyzed.Cases){
  const detail=JSON.parse(fs.readFileSync(path.join(analysisDirectory,r.Id+'.audit.json')));details.push({Id:r.Id,...detail});
  const trace=JSON.parse(zlib.gunzipSync(fs.readFileSync(path.join(root,r.Trace))));const state=Buffer.from(trace.Final,'hex');
  let reference=0;for(const p of trace.Phases){const b=Buffer.from(p.Before,'hex'),c=Buffer.from(p.After,'hex');if(r.Variant==='J'&&b[156]===0&&c[156]===1)reference++;}
  const labels=[r.First,r.Second],last=detail.Proposals.at(-1)?.Query||0;
  const availability=detail.PerfectAvailabilityQueryIntervals.map((count,e)=>{
   const start=e===0?171:181;const perfect=state[191+e]===1&&[...state.slice(start+3,start+7)].every((x,i)=>x===((labels[e]>>i)&1));
   return count+(perfect?r.Queries-last:0);
  });
  reporting.push({Id:r.Id,Construction:auditConstruction(trace),InitialReferenceMeasurements:reference,AdditionalReferenceMeasurements:0,ProbeQueries:detail.ProbeQueries,
   CandidateJointQueries:r.Variant==='J'?r.Queries-detail.FinalValidationQueries:0,DirectLocalQueries:r.Variant==='O'?r.Queries-detail.FinalValidationQueries:0,
   FinalValidationQueries:detail.FinalValidationQueries,GenerationQueries:0,GenerationProposals:r.Proposals,
   PerfectAvailabilityIncludingFinalValidation:availability,Note:'Initial J reference is a subset of candidate joint queries, not a second charge. Generation has charged VM work but no evaluator query.'});
 }
 const p=analyzed.Cases.filter(x=>x.Variant==='P'),o=analyzed.Cases.filter(x=>x.Variant==='O');
 const poDiagnostic=o.map(r=>{
  const other=p.find(x=>x.Seed===r.Seed&&x.Task===r.Task),left=details.find(x=>x.Id===other.Id).Proposals,right=details.find(x=>x.Id===r.Id).Proposals;
  const common=Math.min(left.length,right.length);let first=null;
  const key=x=>JSON.stringify([x.Endpoint,x.CandidateSha256,x.Valid,x.ExactLocalScore,x.ArchiveAfter]);
  for(let i=0;i<common;i++)if(key(left[i])!==key(right[i])){first=i+1;break;}
  return {Seed:r.Seed,Task:r.Task,PSolved:other.Solved,OSolved:r.Solved,PProposals:other.Proposals,OProposals:r.Proposals,CommonProposals:common,
   IdenticalDecisionPrefix:first===null?common:first-1,FirstDivergentProposal:first,
   Compared:'Endpoint, candidate hash, validity, exact local score and archive after retention; paid query counters intentionally differ.'};
 });
 const pChecks=p.reduce((n,x)=>n+x.Mechanism.ExactLocalChecks,0),oChecks=o.reduce((n,x)=>n+x.Mechanism.ExactLocalChecks,0);
 const discoveries=analyzed.Cases.reduce((n,x)=>n+x.Mechanism.FirstPerfectQuery.filter(q=>q!==null).length,0);
 const both=analyzed.Cases.filter(x=>x.Mechanism.FirstBothAvailableQuery!==null).length,solved=raw.Cases.filter(x=>x.Solved).length;
 const statuses={LOCAL_CREDIT_IDENTIFIABILITY:'PASS: 8192 algebraic equalities under the registered assumptions',
  VM_DERIVED_LOCAL_CREDIT_CORRECTNESS:`PASS: ${pChecks} valid P pairs audited exactly`,COMPONENT_DISCOVERY:discoveries?'OBSERVED':'NOT_OBSERVED',
  PERFECT_COMPONENT_PRESERVATION:p.concat(o).some(x=>x.Mechanism.FirstPerfectQuery.some(q=>q!==null))?'PASS_FOR_OBSERVED_P_O_COMPONENTS':'NOT_EXERCISED',
  COMPLEMENTARY_COMPONENT_AVAILABILITY:both?'OBSERVED':'NOT_OBSERVED',VM_NATIVE_JOINT_SYNTHESIS:solved?'OBSERVED_IN_'+[...new Set(raw.Cases.filter(x=>x.Solved).map(x=>x.Variant))].join('_'):'NOT_DEMONSTRATED',
  QUERY_MATCHED_SEARCH_ADVANTAGE:a.PairedEffect>0&&a.ExactSignFlipP<=.05?'DEMONSTRATED_IN_REGISTERED_PANEL':'NOT_DEMONSTRATED',
  COMPUTE_EFFICIENCY_ADVANTAGE:'NOT_ESTABLISHED: query-matched study, separately reported work',DIRECT_LOCAL_ORACLE_DIAGNOSTIC:`COMPLETED: ${o.filter(x=>x.Solved).length}/36 successful O cases; ${oChecks} exact local audits`,
  HISTORICAL_PRESERVATION:'PASS: original evidence and three relocated engine preimages',RESOURCE_COMPLIANCE:'FAIL_ORCHESTRATOR_MEMORY',
  SCIENTIFIC_VALIDITY:'RESOURCE_PROTOCOL_DEVIATION; outcomes and registered statistics retained descriptively',GLIAL_ADVANTAGE:'NOT_TESTED',META_LEARNING:'NOT_TESTED',TOPOLOGY_DISCOVERY:'NOT_TESTED'};
 const sum=(rows,key)=>rows.reduce((n,x)=>n+x[key],0),resources={PrimaryCpuMilliseconds:sum(raw.Cases,'CpuMilliseconds'),AllExecutionCpuMilliseconds:sum(raw.Cases,'CpuMilliseconds')+sum(raw.Cases.map(x=>x.Independent),'CpuMilliseconds'),
  PrimaryVmInstructions:sum(raw.Cases,'VmInstructions'),PrimaryTrialInstructions:sum(raw.Cases,'TrialInstructions'),PrimaryHeldOutVmInstructions:sum(raw.Cases,'HeldOutVmInstructions'),
  PrimaryTrialEvents:sum(raw.Cases,'TrialEvents'),PrimaryHostEvaluationRows:sum(raw.Cases,'HostEvaluationRows'),PrimaryActivations:sum(raw.Cases,'Activations'),
  PeakWorkingSetBytes:Math.max(...raw.Cases.flatMap(x=>[x.PeakWorkingSetBytes,x.Independent.PeakWorkingSetBytes])),
  MaximumMemorySampleIntervalMilliseconds:Math.max(...raw.Cases.flatMap(x=>[x.MaximumMemorySampleIntervalMilliseconds,x.Independent.MaximumMemorySampleIntervalMilliseconds]))};
 resources.OrchestratorObservedPeakWorkingSetBytes=deviation.ObservedPeakWorkingSetBytes;
 const results={...raw,Status:'COMPLETED_WITH_RESOURCE_PROTOCOL_VIOLATION',CompletedCases:108,ActualExecutions:216,SuccessfulInstallations:solved,Statuses:statuses,Resources:resources,ResourceDeviation:deviation,HistoricalPreservation:preservation};
 fs.writeFileSync(path.join(root,'docs/Experiment-007-G-results.json'),JSON.stringify(results,null,2),{flag:'wx'});
 fs.writeFileSync(path.join(root,'docs/Experiment-007-G-analysis.json'),JSON.stringify({...analyzed,InferenceStatus:'DESCRIPTIVE_DUE_TO_RESOURCE_PROTOCOL_DEVIATION',ResourceDeviation:deviation,DetailedMechanisms:details,ReportingAudit:reporting,PairedOracleDiagnostic:poDiagnostic,Statuses:statuses,
  ReportingNote:'Frozen inference and proposal audit are unchanged. ReportingAudit adds the preregistered query categories and final-validation availability interval; initial reference is a subset, never double-counted.'},null,2),{flag:'wx'});
 async function* records(){
  yield Buffer.from(JSON.stringify({Format:'ANAM-007G-v1 NDJSON gzip',Cases:108,Executions:216,Content:'One primary trace per case; independent duplicate hashes and paths in manifest/results',FreezeCommit:raw.FreezeCommit})+'\n');
  for(const x of raw.Cases){for await(const chunk of fs.createReadStream(path.join(root,x.Trace)).pipe(zlib.createGunzip()))yield chunk;yield Buffer.from('\n');}
 }
 await pipeline(Readable.from(records()),zlib.createGzip({level:9}),fs.createWriteStream(path.join(root,'docs/Experiment-007-G-traces.json.gz'),{flags:'wx'}));
 const byTask=freeze.Tasks.map(t=>`| ${t.Name} | ${['J','P','O'].map(v=>raw.Cases.filter(x=>x.Task===t.Name&&x.Variant===v&&x.Solved).length+'/12').join(' | ')} |`).join('\n');
 const table=a.Summary.map(x=>`| ${x.Variant} | ${x.Solved}/36 | ${x.Queries} | ${x.Proposals} | ${x.FirstPerfectComponents} | ${x.BothAvailable} | ${x.PerfectLosses} | ${x.VmInstructions} | ${(x.CpuMilliseconds/1000).toFixed(2)} |`).join('\n');
 const costs=['J','P','O'].map(v=>{
  const r=raw.Cases.filter(x=>x.Variant===v),success=r.filter(x=>x.Solved),fail=r.filter(x=>!x.Solved);
  const mean=(x,k)=>x.length?(sum(x,k)/x.length).toFixed(2):'undefined';
  return `| ${v} | ${success.length} | ${mean(success,'Queries')} | ${mean(success,'VmInstructions')} | ${fail.length} | ${mean(fail,'Queries')} | ${mean(fail,'VmInstructions')} |`;
 }).join('\n');
 const report=`# Experiment 007-G — active local credit and protected component synthesis

Completed 108/108 registered cases: 72 primary J/P and 36 secondary O. Each has a fresh-VM independent-process replay with an identical compressed trace: 216 executions, not 216 independent samples. Complete successful installations: ${solved}/108. Matrix completion is not a functional PASS.

**Resource protocol violation:** the Node orchestration process recorded a ${deviation.ObservedPeakWorkingSetBytes} B peak (${(deviation.ObservedPeakWorkingSetBytes/1048576).toFixed(2)} MiB), exceeding the 512 MiB assignment ceiling. The high-water mark was observed near the end of the batch; all 108 cases were already complete when the process-specific stop check ran, and no process remained to stop. Individual .NET case guards passed, but that does not excuse or exclude orchestration overhead. The original outputs are preserved, the freeze is unchanged, and no scientific cases were rerun. This is not a fully compliant confirmatory execution. The outcome table and registered calculations below are retained descriptively, with the deviation attached.

Prospective freeze commit: ${raw.FreezeCommit}. Branch: experiment/007g-active-local-credit. No policy, operator probability, seed, budget, threshold or frozen analysis changed after confirmatory execution began.

| Task | J | P | O |
|---|---:|---:|---:|
${byTask}

| Arm | Installed | Queries | Component proposals | Endpoint/case first-perfect discoveries | Cases with both archived | Perfect identity losses | Search VM instructions | Primary CPU seconds |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
${table}

Registered P−J calculation on the observed data (descriptive because of the resource deviation): paired success-rate effect ${(100*a.PairedEffect).toFixed(2)} percentage points; exact two-sided 2^12 seed-cluster sign-flip p=${a.ExactSignFlipP}; registered 95% cluster bootstrap [${a.Bootstrap.Interval95.map(x=>(100*x).toFixed(2)).join(', ')}] percentage points. All three tasks stay together within each of twelve clusters. A degenerate zero-success interval is not equivalence. O is a stronger diagnostic teacher and is excluded from this contrast; its comparisons are descriptive.

## Mechanism and interpretation

The 8,192 algebraic checks establish local identifiability under the binary-target, independent-endpoint and complete-output assumptions. Every one of ${pChecks} valid scientific P pairs matched independent private local correctness exactly. O's ${oChecks} valid local proposals also matched the private audit. A valid zero is distinct from an incomplete/invalid pair. Partial local scores can be useful improvement and are not labeled false reward.

The table separates discovery, preservation, complementary availability and complete installation. A missing perfect component is a proposal/budget bottleneck; retention cannot preserve an unseen component. P/O perfect identities, when observed, were never lost. Full synthesis is counted only after a fresh joint validation, an atomic two-program commit and detached held-out 16/16. Probe successes, local perfection and private uninstalled programs are excluded. Detailed per-endpoint trajectories, query IDs, hashes, raw rewards and archive transitions are in the analysis and traces.

A separate reporting-only audit independently reconstructed ${reporting.reduce((n,x)=>n+x.Construction.VerifiedGeneratorDraws,0)} generator draws, all selected operators and all completed retention decisions from the registered formulas. RAM[152] stores the nominal sampled operator; the empty-slot forced restart is reconstructed from occupancy. This clarification changes no learner behavior or frozen inference. Construction writes reconstruct every staged byte, including the constants.

P obtains a more informative signal by spending two actively chosen joint queries. It does not receive the same information for free. The decomposition into two binary outputs and the measuring constants are developer supplied; this is factorized search in a limited architecture, not autonomous discovery of decomposition or biological learning. Held-out raw inputs cover the same four logical rows, not a new truth table. The new J control is not historical C2 B; old C2 conclusions are unchanged.

For the secondary P/O comparison, ${poDiagnostic.filter(x=>x.FirstDivergentProposal===null).length}/36 paired cases have identical candidate, validity, local-score and archive decisions throughout their common proposal prefix. This is measured, not assumed after divergent retention. Among O-only successes, ${poDiagnostic.filter(x=>x.OSolved&&!x.PSolved&&x.FirstDivergentProposal===null).length}/${poDiagnostic.filter(x=>x.OSolved&&!x.PSolved).length} have an identical common prefix. Their proposal counts are ${poDiagnostic.filter(x=>x.OSolved&&!x.PSolved).map(x=>x.Task+' seed '+x.Seed+': P '+x.PProposals+', O '+x.OProposals).join('; ')||'not applicable'}. This diagnoses the price of acquisition and the search opportunity it consumes; it is not evidence that O learns from the original joint signal.

## Work and censoring

| Arm | Successful cases | Mean queries to success | Mean VM instructions to success | Censored cases | Mean queries consumed when censored | Mean VM instructions when censored |
|---|---:|---:|---:|---:|---:|---:|
${costs}

P's fully exhausted cases use 255 queries (254 probes plus final validation), leaving one unused slot. J/O exhausted cases use 256. Failures are censored at their actual stopping condition, never treated as solutions at 256. Initialization/reference measurement, invalid queries and duplicates are charged. Internal trial replays are included in work. Generation consumes charged VM activations but no evaluator query. The reporting audit identifies J's first measured reference as a subset of its candidate queries, not an additional free or double-counted query.

Primary search work: ${resources.PrimaryVmInstructions} VM instructions, including ${resources.PrimaryTrialInstructions} trial instructions; detached held-out work: ${resources.PrimaryHeldOutVmInstructions} additional VM instructions. Trial events: ${resources.PrimaryTrialEvents}; host-evaluated replay rows: ${resources.PrimaryHostEvaluationRows}; learner activations: ${resources.PrimaryActivations}. Primary case CPU ${(resources.PrimaryCpuMilliseconds/1000).toFixed(2)} s; both executions ${(resources.AllExecutionCpuMilliseconds/1000).toFixed(2)} s. These CPU measurements include host evaluation, construction, held-out and serialization inside case processes; outer orchestration and postrun reporting are separate overhead. Costs conditional on success are descriptive and selection-dependent; equal queries do not establish equal compute or a compute-efficiency advantage.

Peak sampled individual-case working set: ${resources.PeakWorkingSetBytes} B; largest phase/post-serialization sampling interval: ${resources.MaximumMemorySampleIntervalMilliseconds.toFixed(3)} ms. The 512 MiB ceiling is a sampled guard, not an OS hard limit. No individual case exceeded its 45 s limit, 8192-instruction activation, 4096-instruction trial or 1280-activation run ceiling. The orchestration process did exceed the memory ceiling and is separately flagged; its peak is not hidden behind the smaller case-process maximum.

The orchestration process performed whole-file historical hashing (including 250 MB compressed artifacts) and whole-case postrun JSON parsing in an unbounded Node heap, outside the per-case .NET watchdog. The precise allocation source of the high-water mark was not profiled, so it is not attributed exclusively to one operation. The engineering resource gate was insufficient for the full harness. Final postprocessing uses a 192 MiB Node heap plus a separate 100 ms / 512 MiB watchdog. A separate postrun verifier replaces whole-file hashing with a reusable 1 MiB buffer while checking the same expected hashes. The original frozen verifier remains unchanged. These repairs do not retroactively repair the original study. Before any future confirmatory run, bound and preflight the entire orchestration/audit path. No new study or higher limit was introduced here.

## Separate conclusions

${Object.entries(statuses).map(([k,v])=>'- '+k+' = '+v).join('\n')}

## Preservation and reproduction

32,514 engineering assertions passed in two independent processes; their probe trace hashes match. The original baseline contains 396 preserved files, and ${preservation.HistoricalManifestEntries} historical manifest entries verify. Three engine preimages are preserved byte-for-byte; historical source replay must use those originals, not silently substitute the new opt-in O extension. Nineteen isolated historical regression groups passed, including the documented 006F CLR settings. Old scientific matrices were hash-verified, not rerun. A separately restored source bundle was rebuilt without package sources; its neutral P trace exactly matched the frozen binary's trace. No Ollama, GPU inference, external candidate LLM or paid API was used.

The [feasibility record](Experiment-007-G-feasibility.md), [preregistration](Experiment-007-G-preregistration.md), [seed digests](Experiment-007-G-seeds.json), [freeze](Experiment-007-G-freeze.json), [results](Experiment-007-G-results.json), [analysis](Experiment-007-G-analysis.json), [compressed traces](Experiment-007-G-traces.json.gz) and [manifest](Experiment-007-G-manifest.json) are separate artifacts. The source/runtime bundle supports exact detached reproduction. The freeze commit stages only new 007-G files; pre-existing changes remain unstaged, with the actual source dependency closure preserved in the bundle.

From the repository root, use fresh output directories:

\`\`\`powershell
dotnet build tests/Anam.ActiveCredit.Tests
dotnet tests/Anam.ActiveCredit.Tests/bin/Debug/net10.0/Anam.ActiveCredit.Tests.dll results/007g-preflight-new
node scripts/run-experiment007g.cjs results/007g-reproduction-new
node scripts/analyze-experiment007g.cjs results/007g-reproduction-new results/007g-audit-new
node scripts/restore-experiment007g.cjs results/007g-restored-new
node results/007g-restored-new/scripts/run-experiment007g.cjs results/007g-detached-new --detached
\`\`\`

No additional glial, topology or meta-learning study was run or scheduled.
`;
 fs.writeFileSync(path.join(root,'docs/Experiment-007-G.md'),report,{flag:'wx'});
 const entry=p=>({Path:path.relative(root,p).replaceAll('\\','/'),Sha256:sha(p)});
 const artifacts=[...names.filter(x=>!x.endsWith('manifest.json')),...['feasibility.md','preregistration.md','seeds.json','freeze.json','source.json.gz'].map(x=>'Experiment-007-G-'+x)].map(n=>entry(path.join(root,'docs',n)));
 const caseFiles=raw.Cases.flatMap(x=>[x.Trace,x.IndependentTrace].flatMap(p=>[p,path.posix.join(path.posix.dirname(p),'result.json')])).map(p=>entry(path.join(root,p)));
 const manifest={Version:'ANAM-007G-v1',FreezeCommit:raw.FreezeCommit,Artifacts:artifacts,Sources:freeze.Sources,Binaries:freeze.Binaries,EngineeringEvidence:freeze.EngineeringEvidence,
  ReportingSources:[entry(__filename),entry(path.join(root,'scripts/audit-experiment007g-construction.cjs')),entry(path.join(root,'scripts/verify-experiment007g-streaming.cjs'))],ReproductionEvidence:[entry(path.join(root,'results/007g-source-reproduction.json'))],
  ResourceDeviationEvidence:[entry(path.join(root,'results/007g-resource-deviation.json')),entry(path.join(root,'results/007g-analysis-resources.json'))],CaseFiles:caseFiles,HistoricalPreservation:preservation,Statuses:statuses,TraceFormat:'gzip NDJSON: header then 108 complete primary trace objects; duplicate independent traces hash-verified separately',
  ReportingCpuMicroseconds:process.cpuUsage(started)};
 fs.writeFileSync(path.join(root,'docs/Experiment-007-G-manifest.json'),JSON.stringify(manifest,null,2),{flag:'wx'});
 console.log(JSON.stringify({Statuses:statuses,Resources:resources,Primary:a},null,2));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
