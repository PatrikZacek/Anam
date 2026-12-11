// Packages validated engineering evidence only; never modifies frozen historical artifacts.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib'),cp=require('child_process');
const root=path.resolve(__dirname,'..'),input=path.resolve(process.argv[2]||'results/007fc1-validation-v4');
const read=p=>JSON.parse(fs.readFileSync(p));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const entry=p=>({Path:p,Sha256:sha(path.join(root,p)),Bytes:fs.statSync(path.join(root,p)).size});
const validation=read(path.join(input,'validation.json')),primary=read(path.join(input,'primary/results.json')),replay=read(path.join(input,'replay/results.json'));
if(validation.Status!=='ENGINEERING_VALIDATION_PASS'||!validation.IndependentReplay||!validation.HistoricalCoverage.ExactCensus||!validation.HistoricalCoverage.ExactTrace)throw Error('Engineering validation incomplete');
const trace=path.join(input,'primary/traces.json.gz');
if(sha(trace)!==validation.TraceSha256||sha(trace)!==sha(path.join(input,'replay/traces.json.gz')))throw Error('Trace mismatch');
const records=JSON.parse(zlib.gunzipSync(fs.readFileSync(trace)));
// Recheck historical hashes after all execution, rather than relying only on the initial check.
for(const name of ['007-E','007-F-A','007-F-B']){
 const manifest=read(path.join(root,'docs/Experiment-'+name+'-manifest.json'));
 for(const [section,rows] of Object.entries(manifest))if(section!=='SourcePreimages'&&Array.isArray(rows))for(const row of rows)
  if(row.Path&&row.Sha256&&sha(path.join(root,row.Path))!==row.Sha256.toUpperCase())throw Error('Historical evidence changed '+row.Path);
}
const paths=['docs/Experiment-007-F-C1-results.json','docs/Experiment-007-F-C1-traces.json.gz','docs/Experiment-007-F-C1-manifest.json'];
if(paths.some(p=>fs.existsSync(path.join(root,p))))throw Error('Refusing to overwrite engineering deliverables');
const measured=records.filter(r=>r.CodeBytes).map(r=>({Policy:r.Policy,CodeBytes:r.CodeBytes,CompleteCandidates:256,VmInstructions:r.VmInstructions,ShamRegulatoryUpdates:r.GlialUpdates}));
const results={...primary,Status:'GLIAL_INTEGRATION_ENGINEERING_PASS',Version:'007FC1-engineering-v1',ScientificFreeze:false,
 MechanicsStatus:primary.Status,CheckCount:primary.Checks.length,NewScientificCases:0,
 Domains:[{Id:0,Endpoint:1,IncidentSynapses:[[0,1],[2,1]]},{Id:1,Endpoint:4,IncidentSynapses:[[0,4],[2,4]]}],
 Controls:['A: original','B: endpoint-aware','C: active local modulation','D: sham'],PolicyMeasurements:measured,
 ModeledMemory:{NeuronRamBytes:2048,CellStateBytes:32,CellConfigurationReservationBytes:16,SessionBytes:16,
  AdditionalPersistentBytes:64,TotalPersistentDataBytes:2112,AdditionalDiagnosticCapacityBytes:65536,TotalAdditionalBudgetBytes:65600,
  LegacyProgramProtocolSynapseAndTrialBudgets:'Unchanged; separate existing ledger',TrialSnapshotForkCapBytes:262144},
 IndependentProcessReplay:{Exact:true,TraceSha256:validation.TraceSha256,Checks:replay.Checks.length,CpuMilliseconds:replay.CpuMilliseconds,ClrAllocatedBytes:replay.ClrAllocatedBytes,PeakWorkingSetBytes:replay.PeakWorkingSetBytes},
 Provenance:{VmChildren:records.filter(r=>r.Kind==='vm-child').length,TraceEncoding:'gzip UTF-8 JSON array; neutral records, cell transitions, per-child VM writes and hashes',
  DomainTopology:'Fixed incident-edge map above; cell updates consume only assigned local response and permitted aggregate rewards'},
 HistoricalValidation:validation,
 Limitations:['Neutral mechanism success is not autonomous synthesis.','Conditional aggregate improvement does not prove individual correctness.',
  'No new full scientific matrix or sealed panel was run.','Cell lifetime is measured in candidate updates.',
  'Session checkpoint is required; a machine-only checkpoint omits glia.','A uses the original activation pattern; B/C/D share a two-phase pattern.',
  'Complete-packet endpoint swaps are invariant under OR aggregation and are not an informative ablation.',
  'Existing combined 006F regressions need the documented CLR runtime settings; historical source remains unchanged.']};
fs.writeFileSync(path.join(root,paths[0]),JSON.stringify(results,null,2),{flag:'wx'});
fs.copyFileSync(trace,path.join(root,paths[1]),fs.constants.COPYFILE_EXCL);
const sources=[...['GlialDomain','GlialObservation','GlialSignal','GlialTransition','NeuralMachine.TrainingRevision'].map(n=>'src/Anam.Engine/'+n+'.cs'),
 ...['GlialMode','Experiment007FC1Session','Experiment007FC1Scaffold','Experiment007FC1Retention','Experiment007FC1Network','Experiment007FC1Operators','Experiment007FC1MechanismFixture'].map(n=>'src/Anam.Experiments/'+n+'.cs'),
 ...['Anam.Glial.Tests','Anam.HistoricalReplay'].flatMap(n=>['tests/'+n+'/'+n+'.csproj','tests/'+n+'/Program.cs']),
 'scripts/verify-experiment007fc1.cjs','scripts/package-experiment007fc1.cjs'];
const artifacts=['docs/Experiment-007-F-C1-architecture.md','docs/Experiment-007-F-C1-engineering.md',paths[0],paths[1],'docs/Experiment-007-F-C2-proposal.md'];
const manifest={Version:'007FC1-engineering-v1',Status:results.Status,ScientificFreeze:false,Branch:'experiment/007fc-astrocyte-integration',
 BaseBranch:'experiment/007fb-generator-comparison',BaseHead:cp.execFileSync('git',['rev-parse','HEAD'],{cwd:root,encoding:'utf8'}).trim(),
 Sources:sources.map(entry),Artifacts:artifacts.map(entry),HistoricalManifestFiles:['007-E','007-F-A','007-F-B'].map(n=>entry('docs/Experiment-'+n+'-manifest.json')),
 HistoricalHashesRecheckedAfterExecution:true,IndependentTraceSha256:validation.TraceSha256,
 ValidationEvidence:['validation.json','primary/results.json','replay/results.json',...validation.Commands.map(c=>c.Name+'.log')].map(p=>entry(path.relative(root,path.join(input,p)).replaceAll('\\','/'))),
 Reproduction:'node scripts/verify-experiment007fc1.cjs results/007fc1-reproduction-fresh',
 Packaging:'node scripts/package-experiment007fc1.cjs <validated-output-directory> (refuses existing deliverables)',
 PriorWorkingTree:'Pre-existing tracked modifications and untracked historical work preserved; no reset, stash or commit performed.'};
fs.writeFileSync(path.join(root,paths[2]),JSON.stringify(manifest,null,2),{flag:'wx'});
console.log(results.Status+'; '+primary.Checks.length+' checks; '+validation.TraceSha256);
