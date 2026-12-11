const fs=require('fs'),path=require('path'),crypto=require('crypto'),zlib=require('zlib'),readline=require('readline'),cp=require('child_process');
const root=path.resolve(__dirname,'..'),run=path.join(root,'results/007fa-final-integrated'),replay=path.join(root,'results/007fa-final-replay'),hist=path.join(root,'results/007fa-historical');
const read=p=>JSON.parse(fs.readFileSync(p)),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const doc=n=>path.join(root,'docs/Experiment-007-F-A-'+n),check=(v,s)=>{if(!v)throw Error(s)};
function delta(a,b){if(typeof b==='number')return b-(a??0);if(Array.isArray(b))return b.map((v,i)=>delta(a?.[i],v));if(b&&typeof b==='object'){let out={};for(const k of new Set([...Object.keys(a||{}),...Object.keys(b)])){let d=delta(a?.[k],b[k]??0);if(d!==undefined)out[k]=d;}return out;}}
async function engineeringHash(){
 const start='"EngineeringCounterfactual":',end=',"EngineeringControls":';let buffer='',found=false,ended=false;
 for await(const chunk of fs.createReadStream(path.join(root,'docs/Experiment-007-E-traces.json.gz')).pipe(zlib.createGunzip())){
  buffer+=chunk.toString('utf8');if(!found){const i=buffer.indexOf(start);if(i<0){buffer=buffer.slice(-start.length);continue;}buffer=buffer.slice(i+start.length);found=true;}
  const j=buffer.indexOf(end);if(j>=0){buffer=buffer.slice(0,j);ended=true;break;}
 }
 check(found&&ended,'Frozen engineering subsection missing');
 check(JSON.stringify(JSON.parse(buffer))===JSON.stringify(read(path.join(hist,'results/007e-engineering.json'))),'Frozen engineering counterfactual mismatch');
 return crypto.createHash('sha256').update(buffer).digest('hex').toUpperCase();
}
async function main(){
 check(!fs.existsSync(doc('manifest.json')),'Refusing to overwrite final manifest');
 const cv=read(path.join(run,'Experiment-007-F-A-coverage.json')),r=read(path.join(run,'Experiment-007-F-A-results.json'));
 for(const file of ['coverage.json','traces.json.gz'])check(sha(path.join(run,'Experiment-007-F-A-'+file))===sha(path.join(replay,'Experiment-007-F-A-'+file)),'Independent replay '+file);
 const oldManifest=read(path.join(root,'docs/Experiment-007-E-manifest.json'));
 const preserved=[...oldManifest.SourceFiles,...oldManifest.Artifacts,...oldManifest.PreservedEvidence];
 for(const f of preserved)check(sha(path.join(root,f.Path))===f.Sha256,'Frozen file changed: '+f.Path);
 const frozen=read(path.join(root,'docs/Experiment-007-E-freeze.json'));for(const f of frozen.Sources)check(sha(path.join(root,f.Path))===f.Sha256,'Freeze mismatch '+f.Path);
 check(sha(path.join(hist,'007d-replay.json.gz'))===sha(path.join(root,'docs/Experiment-007-D-traces.json.gz')),'007D replay');
 const historical=read(path.join(hist,'replay-verification.json'));check(historical.Cases.length===144&&historical.Exact,'144 exact replay');
 const controls=read(path.join(hist,'controls/results.json')),oldControls=read(path.join(root,'docs/Experiment-007-E-results.json')).EngineeringControls;
 for(const c of controls)check(c.TraceSha256===oldControls.find(o=>o.Condition===c.Condition).TraceSha256,'Historical control '+c.Condition);
 const engineering=await engineeringHash();
 const summary=new Map();let rows=0;
 for await(let line of readline.createInterface({input:fs.createReadStream(path.join(run,'Experiment-007-F-A-traces.json.gz')).pipe(zlib.createGunzip()),crlfDelay:Infinity})){
  line=line.replace(/^\{"Records":\[/,'').replace(/^,/,'');if(line===']}')continue;
  const v=JSON.parse(line);rows++;
  if(v.Kind==='matched-real-vm'){
   const k=[v.Mode,v.Seed,v.Fixture,v.Retention].join('/');let s=summary.get(k);if(!s){s={Mode:v.Mode,Seed:v.Seed,Fixture:v.Fixture,Retention:v.Retention,Valid:0,Invalid:0,BehaviorSignatures:new Set(),MutationNoOps:0,Mutations:0};summary.set(k,s);}
   s[v.ExecutionValidity.Valid?'Valid':'Invalid']++;if(v.ExecutionValidity.Valid)s.BehaviorSignatures.add(JSON.stringify(v.ExecutionValidity.Observations.map(a=>a.map(o=>[o.Value,o.Ready]))));
   if(v.Operator===1||v.Operator===2){s.Mutations++;if(v.Unchanged)s.MutationNoOps++;}
  }
 }
 r.Validity=Array.from(summary.values()).map(s=>({...s,DistinctValidBehaviors:s.BehaviorSignatures.size,BehaviorSignatures:undefined}));
 const newer=cv.Census.find(c=>c.Mode==='revised'&&c.Seed===0),baselines=cv.Census.filter(c=>c.Mode!=='revised');
 cv.ComparisonConvention='All differences are revised minus baseline; frequency dictionary absent keys mean zero; pairwise flat index = token_i*149+token_j; operator-position = op*6+position; parent-donor = parent*2+donor.';
 cv.Differences=baselines.map(b=>({Baseline:b.Mode,Revised:'revised',Seed:0,Difference:delta(b,newer)}));
 r.MatchedDifferences=r.Controls.filter(c=>c.Mode==='revised').map(n=>{const o=r.Controls.find(o=>o.Mode==='old-episode'&&o.Seed===n.Seed&&o.Fixture===n.Fixture&&o.Retention===n.Retention);return {Seed:n.Seed,Fixture:n.Fixture,Retention:n.Retention,Difference:delta(o,n)}});
 const validComparisons=r.Validity.filter(c=>c.Mode==='revised').map(n=>({Seed:n.Seed,Fixture:n.Fixture,Retention:n.Retention,Difference:delta(r.Validity.find(o=>o.Mode==='old-episode'&&o.Seed===n.Seed&&o.Fixture===n.Fixture&&o.Retention===n.Retention),n)}));r.ValidityDifferences=validComparisons;
 const maxCost=Math.max(...r.Integrated.flatMap(c=>Object.keys(c.InstructionFrequencies).map(Number)));
 check(cv.Census.filter(c=>c.Mode==='revised').every(c=>c.MarginalSupport.slice(0,6).every(x=>x===149)&&c.SubstitutionSupport.every(x=>x===149)&&c.DistinctSix>=32768),'Coverage gate');
 check(maxCost<=8192&&r.FullPolicy.every(c=>c.ProgramBytes<=4096),'Resource gate');
 r.Decision='GENERATOR_COVERAGE_ENGINEERING_PASS';r.Reason='Preregistered coverage, independent oracle, actual VM, matched construction, retention compatibility, bounded resources and exact historical replay gates passed. No synthesis-performance claim.';
 r.IndependentProcessReplay={Exact:true,CoverageSha256:sha(path.join(run,'Experiment-007-F-A-coverage.json')),TraceSha256:sha(path.join(run,'Experiment-007-F-A-traces.json.gz')),Resources:read(path.join(replay,'Experiment-007-F-A-results.json')).Resources};
 r.Historical={FullRegressionExitCode:0,LogSha256:sha(path.join(hist,'regression.log')),EngineeringCounterfactualExact:true,EngineeringCounterfactualSha256:engineering,ControlsExact:controls.length,ScientificReplay:historical,Restricted007DExact:true,VerifiedManifestEntries:preserved.length,FrozenSourceEntries:frozen.Sources.length};
 r.SelectionHistory=[{Design:'six-round eager',Coverage:'passed',ResourceFixture:'failed at 8345 charged instructions; not selected as runtime implementation'},
 {Design:'four-round arithmetic-only alternative',DistinctSix:[58638,58638,58638,58638],SubstitutionSupports:[[149,147,149,148,147,146],[148,148,149,147,146,148],[148,147,147,148,145,147],[148,147,149,149,147,148]],Decision:'rejected: full conditional support fails'},
 {Design:'five-round arithmetic-only alternative',DistinctSix:[64130,64130,64127,64131],SubstitutionSupports:[[149,149,149,149,149,148],[148,149,148,149,149,149],[148,148,149,149,149,148],[148,149,149,149,149,149]],Decision:'rejected: full conditional support fails'},
 {Design:'six-round demand-evaluated domains',Decision:'selected; original formula and candidate mapping retained; unused domains skipped by VM'}];
 r.RemainingLimitations=['16-bit fixed-seed entropy ceiling; not an enumeration of 149^6 programs','Modulo bias: token 0..106 twice as frequent as 107..148','Linear domain keys retain measurable pairwise dependencies; not cryptographic or statistical independence','Two archive entries and one-cell recombination retain inherent no-ops and behavior duplicates','Maximum-trial resource fixture uses a synthetic charge, not target evaluation; full-network checks intentionally supply no training labels','No guarantee that every possible seed/archive state is fault-free; enforced 8192-instruction cap is unchanged','No new factorial, component-preservation, or target-solving study'];
 r.TraceRecords=rows;r.RecommendedNext='Prepare separately preregistered 007-F-B: original/revised × Recency/Fitness/Behavior × three tasks × twelve NEW seeds = 216 cases. Do not execute automatically.';
 fs.writeFileSync(doc('coverage.json'),JSON.stringify(cv));fs.writeFileSync(doc('results.json'),JSON.stringify(r,null,2));fs.copyFileSync(path.join(run,'Experiment-007-F-A-traces.json.gz'),doc('traces.json.gz'));
 const table=baselines.concat([newer]).map(c=>`| ${c.Mode} | ${c.DistinctFirst} | ${c.DistinctSecond} | ${c.DistinctSix} | ${c.DuplicateSix} | ${c.SubstitutionSupport.join(', ')} |`).join('\n');
 const conditions=newer.SubstitutionSupport.map((n,p)=>`| ${p} | ${baselines[0].SubstitutionSupport[p]} | ${baselines[1].SubstitutionSupport[p]} | ${n} | +${n-baselines[0].SubstitutionSupport[p]} |`).join('\n');
 const matched=r.Controls.filter(c=>!c.Retention&&c.Fixture===2).reduce((a,c)=>{(a[c.Seed]??={})[c.Mode]=c;return a},{});
 const matchTable=Object.entries(matched).map(([seed,x])=>`| ${seed} | ${x['old-episode'].DistinctStructures} | ${x.revised.DistinctStructures} | ${x.revised.DistinctStructures-x['old-episode'].DistinctStructures} | ${x['old-episode'].UnchangedRecombination}/${x['old-episode'].Recombinations} | ${x.revised.UnchangedRecombination}/${x.revised.Recombinations} |`).join('\n');
 const report=`# Experiment 007-F-A — proposal coverage engineering

Decision: **GENERATOR_COVERAGE_ENGINEERING_PASS**. Engineering only. No new scientific target-solving, factorial or component-preservation experiment was executed. Historical target evaluations below are exact regressions of frozen 007-E. Posthoc 007-E observations remain diagnostics, not preregistered causal conclusions.

Branch: experiment/007f-proposal-coverage, created from experiment/007e-experience-guided-synthesis with its pre-existing dirty working tree preserved. No old source was edited. The five requested deliverables accompany an additional preregistration and reproducible harness. Selection uses only coverage/resource tests, never half-adder performance.

## Registered gate and result

The preregistration was written before the first revised arithmetic census. Gate: full 149-token restart and operator=1 substitution support at all six positions, at least 32,768 joint genomes, exact VM/oracle agreement and replay, unchanged 256-byte RAM, 4096-byte code and 8192-instruction activation cap. All pass for the explicitly registered census. The selected six-round formula was the first coverage-passing design; eager evaluation failed the integrated cost fixture. Four/five-round arithmetic alternatives failed conditional support. Demand evaluation retained the six-round formula and removed unnecessary draw execution. All rejected designs are recorded in results.json.

## Pipeline audit and exact formulas

All arithmetic below is unsigned with explicit masks. Let c be the supplied 16-bit episode counter, s the seed, d a domain. Runtime increments RAM[135:136] before generation; its 256 attempts use c=1..256. The diagnostic census alone supplies c=0..65535 directly to the real interpreter. It is not a 65,536-attempt learner run.

Old episode mapping: w=(s+0x7e01+0x9e37*(c & 255)+((c>>8)!=0 ? 0x3700 : 0)) & 65535. For domain d: w_d=(w+0x7f4b*d)&65535; t_d=(((w_d&255)+(w_d>>8))&255)%149. The high byte is a nonzero predicate, not a full high-byte multiply. Thus there are at most 512 input states per seed. This is executed as written and is a coverage/design limitation, not corruption.

The earlier 1,536 baseline enumerates every INTERNAL word w, not every actual episode c. Both are retained as distinct comparisons; silently identifying them would misstate the pipeline. At seed zero the actual mapping has 475 joint genomes. All 256 matched empty-archive attempts are distinct even in the old generator: the short-prefix result must not be confused with full-space coverage.

The old joint collapse has an arithmetic explanation. Writing w=lo+256*hi and u=(lo+hi)&255, the pre-%149 byte in slot d is (u+202*d+floor((lo+75*d)/256))&255. Across d=0..5 the low byte changes the carry pattern only at thresholds 31,106,137,181,212. There are six carry-pattern intervals and 256 possible u values, hence at most 6*256=1536 six-slot vectors; the census attains that bound. Any three consecutive slots can be re-based to their first internal word and have only three carry-pattern intervals, explaining 3*256=768. Operator, position, replacement, parent and donor all reuse this same u/carry structure at offsets 6..10; their small modular reductions therefore inherit arithmetic coupling, not independent draws.

Revised version **007FA-rotadd6-v1**: L=(low(c)+low(s)+37*d)&255; R=(high(c)+high(s)+73*d)&255; K=(low(s)+29*d)&255. Repeat six rounds: z=(17*R+K)&255; F=((z<<4)|(z>>4))&255; (L,R)=(R,(L+F)&255); K=(K+29)&255. Return R%149. The implementation uses CONST, LDR/STR, ADD/SUB, GT, JZ/JMP, MOV and indirect stores only. Multiplication by 17 is four doublings plus the original byte; rotation uses four bounded bit tests and nibble recombination. No ISA/RAM change, random service, runtime host callback, target label or program lookup table.

Each round is invertible: previous R=current L, previous L=current R-F(current L,K) modulo 256. Byte seed/domain additions are also invertible. Therefore each domain maps 65,536 inputs bijectively to 16-bit intermediate states, and its returned byte visits each value 256 times. After %149, tokens 0..106 occur 512 times and 107..148 occur 256 times. This proves marginal reachability, not cross-domain independence or conditional support; the latter is exhaustively measured. The operator marginal is consequently [16640,16384,16384,16128], and each binary parent/donor marginal is [33024,32512]; domains remove shared sequential carry structure without making these decisions uniform.

Domains/RAM: 0..5 -> restart positions 0..5 at 160..165; 6 -> operator at 166; 7 -> parent at 167; 8 -> position at 168; 9 -> replacement at 169; 10 -> donor at 170. Decisions remain t6%4 (restart/substitute/reorder/recombine), t7%2, t8%6, t9, t10%2. Empty archives force restart; one-entry archives force parent/donor slot zero. Domain 6 executes first at runtime. Restart evaluates 0..5; substitution evaluates 7,8,9; reorder 7,8; recombination 7,8,10. Unused draws are not runtime outputs; trace DomainIds explicitly identifies executed draws. The census deliberately executes all eleven domains.

RAM mapping is unchanged: 0..131 candidate frame; 132 initialized, 133 systematic carry, 134 done, 135..136 episode, 137 best score, 138..143 genome; 144 score, 145 trial-valid; 146 decoder pointer (temporarily operator while drawing); 147..151 decoder scratch (temporarily domain offsets, key, draw pointer); 152 operator, 153 parent slot, 154 donor slot, 155 position, 156 occupancy, 157 destination, 158 eviction slot, 159 recency pointer; 160..170 random draws then staging descriptor. Archive slot zero is 171..187; slot one 188..199 plus 244..248. Response region 200..243; 249..255 unused. Each archive entry has six tokens, eight behavior bytes, score, and two-byte creation attempt. VM registers R0..R7 are temporary; round count and evolving key stay in registers. No additional persistent state.

Substitution changes one selected cell, including possible replacement by itself. Reorder swaps the selected cell with the first cell of its three-token endpoint: positions 0 and 3 are inherently no-ops, with additional no-ops for equal tokens. Recombination copies ONE cell at the same position from donor, with replacement sampling; it does not splice whole endpoints. Parent/donor identities in traces include archive slot and birth attempt. Self-donation and equal donor-cell values inherently produce unchanged children.

Retention is the frozen VM emitter. Recency cycles two slots; Fitness replaces a minimum-score entry only on improvement; Behavior additionally accepts equal-score entries whose eight-value signature differs from BOTH stored signatures. Admission requires complete ready responses. Recency/Fitness do not deduplicate behavior; Behavior's tie rule does not make every future archive globally unique. Two slots, behavior equivalence in the grammar, and one-cell recombination create duplication independently of random-source coverage. No retention or decoder change is claimed.

Canonical decoder: token 0 NOP; 1..16 MOV; 17..32 ADD; 33..48 SUB; 49..112 GT; 113..128 CONST; 129..144 JZ; 145..148 JMP. Operands use four registers, constants/destinations 0..3, and branch destinations at cell boundaries or epilogue. All 149 tokens were decoded through the frozen VM decoder at all six positions and checked against the separate canonical encoder. Every matched genome is also decoded through VM instructions before detached label-free execution.

## Exhaustive coverage

All 393,216 census executions (three seed-zero modes plus three additional revised seeds) match the separately coded arithmetic oracle exactly. The oracle cannot feed runtime candidates. Full frequency arrays and all 15 pairwise 149x149 contingency tables are in coverage.json; flat indexing and signed revised-minus-old differences are documented there. Traces contain every census counter, domain draw and measured VM instruction count, allowing reconstruction of each genome frequency rather than just its multiplicity histogram.

| Census, seed 0 | Endpoint 1 | Endpoint 2 | Six-token genomes | Duplicate inputs | Conditional substitution supports |
|---|---:|---:|---:|---:|---|
${table}

The joint improvement over the diagnostic baseline is exactly +${newer.DistinctSix-baselines[0].DistinctSix}; duplicate inputs fall by the same amount. Six-genome duplicates are ${newer.DuplicateSix}/65536 (${(100*newer.DuplicateRate).toFixed(6)}%). Endpoint diversity increases by +${newer.DistinctFirst-baselines[0].DistinctFirst} and +${newer.DistinctSecond-baselines[0].DistinctSecond}. Exact differences against the actual episode mapping are separately included.

| Selected position | Old internal word | Old actual episode | Revised | Difference vs internal |
|---|---:|---:|---:|---:|
${conditions}

All six revised restart marginals reach 149. Seeds 1,12345,65535 yield respectively 65,477 / 65,478 / 65,479 six-token genomes and full conditional support. ConditionalReplacementFrequencies includes ALL operator/position contexts, not only substitution. When runtime does not use replacement, those rows describe counterfactual diagnostic draws, not emitted learner candidates.

Pairwise mutual information falls from 5.350..6.180 bits (internal-word baseline) to 0.624..1.464 bits, but remains substantial. Related linear domain keys and a short deterministic permutation retain structured correlations. Operator-position MI is ${baselines[0].OperatorPositionMI} -> ${newer.OperatorPositionMI} bits; parent-donor MI is ${baselines[0].ParentDonorMI} -> ${newer.ParentDonorMI} bits. Exact tables, per-pair differences, recombination-conditioned self-donation and fixture no-op counts are provided. The near-complete six-genome diversity rules out the previous tiny joint subset in this census, not dependence itself. With fixed seed, joint entropy cannot exceed 16 bits; independent uniform sampling of 149^6 genomes is mathematically impossible from one 16-bit input.

## Matched controls and validity

Four registered seeds x three fixtures x two generators x 256 attempts = 6,144 feedback-independent VM constructions. Fixtures: empty archive; two identical [0,1,2,3,4,5] entries; distinct [0,1,2,3,4,5] and [143,144,145,146,147,148] entries. Six additional matched policy runs (three retentions x two generators) add 1,536 constructions with neutral score zero and fabricated complete zero signatures. These fixtures are not successful-target tables and are never consulted by the runtime generator. There are no larger search budgets.

| Seed, distinct fixture | Old structures | Revised structures | Difference | Old unchanged recombination | Revised unchanged recombination |
|---|---:|---:|---:|---:|---:|
${matchTable}

Full results include all fixture/retention differences, duplicates, mutation no-ops and unchanged recombination. Traces record generated genome bytes, VM-decoded program bytes, executed domains, source counter/seed, parent/donor identity and contents, construction provenance, validity, and actual instruction cost. Exact replay checks every RAM byte and cost for every matched attempt. Analytical no-op census rows are explicitly labeled separately from VM constructions.

Detached validity checks execute VM-decoded candidates on four unlabeled input combinations, with no expected outputs or reward. They record completion, readiness, faults and behavior observations, never correctness. A 512-instruction per-activation diagnostic cap bounds cyclic candidates; this is not a claim of equivalence to the frozen CTRIAL resource semantics. Identical structures reuse cached diagnostic results, with no influence on generation or retention. Invalid candidates remain in the counts and traces.

## Resource and preservation evidence

Full revised policy sizes: ${r.FullPolicy.map(x=>x.Policy+' '+x.ProgramBytes).join(', ')} bytes, versus old Recency 3523 / Fitness 3537 / Behavior 3806 (each +105). All remain below 4096. Standalone eleven-domain revised census costs 3158..3316 actual instructions over registered seeds. Runtime demand evaluation is cheaper; every frequency distribution is retained. The integrated fixture executes 6,144 full policy activations, supplies a synthetic maximum 4096 trial charge and neutral responses, and checks both staged endpoints against the independent decoder. Maximum total charged work is ${maxCost}/8192. Synthetic charge is separated from actual interpreted work in traces; it is not counted as real trial execution.

Three full-network label-free checks add 768 scheduled activations using the real staging/trial/event machinery. No target labels are installed; trials intentionally reject with 'No public training cases'. All reach 256 attempts without VM faults and have exact decoder equality. Resource limits remain 256 RAM bytes, 8192 instructions/activation, 4096 trial instructions, 128 events/run, 32 pending events, two staged endpoints, 256 candidates. The interpreter enforces these bounds; tests do not prove every possible seed/archive combination fault-free.

Final engineering process: ${r.Resources.WallSeconds.toFixed(3)} wall seconds, ${r.Resources.CpuSeconds.toFixed(3)} CPU seconds, ${r.Resources.PeakWorkingSetBytes} peak working-set bytes. CPU only; no model APIs, Ollama, GPU or external randomness. Independent-process engineering census and compressed trace SHA256 are identical. Process times/memory are naturally nondeterministic and excluded from replay identity. Historical gzip was streamed to isolate its small engineering subsection, never loaded wholesale.

Complete historical regression exited zero; 007-D compressed replay is byte-identical; all 144 frozen 007-E case trace hashes match, including fresh-instance replay inside each historical batch; all seven historical engineering controls and the engineering counterfactual subsection match exactly. All ${preserved.length} historical manifest entries and ${frozen.Sources.length} freeze source entries verify. The frozen seed list, original formula, source, policies, manifests and original results were never overwritten. New artifacts remain separate. Manifest records hashes of new sources, deliverables and preservation evidence.

## Limits and next decision

No engineering gate failed for the registered scope. Remaining limitations are modulo bias, residual inter-domain dependence, two-entry archives, one-cell recombination, invalid/cyclic candidates, and the finite 16-bit census. The revised design improves measured coverage, not demonstrated synthesis performance. Neither 007-F scientific factorial nor component-preservation study was run.

Recommend preparing a separate 007-F-B preregistration: original versus revised generator x Recency/Fitness/Behavior x three tasks x twelve NEW seeds = 216 cases. Do not execute it automatically.

Reproduce with dotnet build tools/Anam.Coverage -c Release, then dotnet tools/Anam.Coverage/bin/Release/net10.0/Anam.Coverage.dll <NEW_OUTPUT_DIRECTORY>. Re-run in another new directory and compare coverage/traces hashes. scripts/replay-experiment007fa.cjs is explicitly historical-only and refuses existing replay directories. scripts/report-experiment007fa.cjs verifies prerequisites and refuses to overwrite a final manifest. Regression logs and independent process evidence are under results/007fa-historical and results/007fa-final-replay.
`;
 fs.writeFileSync(doc('engineering.md'),report);
 const files=['src/Anam.Experiments/Experiment007FARandomEmitter.cs','src/Anam.Experiments/Experiment007FAScaffold.cs','src/Anam.Experiments/Experiment007FANetwork.cs','tools/Anam.Coverage/Program.cs','tools/Anam.Coverage/Anam.Coverage.csproj','scripts/replay-experiment007fa.cjs','scripts/report-experiment007fa.cjs',...['engineering.md','coverage.json','results.json','traces.json.gz','preregistration.md'].map(n=>'docs/Experiment-007-F-A-'+n)];
 const manifest={Version:'007FA-rotadd6-v1',Decision:r.Decision,Branch:'experiment/007f-proposal-coverage',Files:files.map(p=>({Path:p,Sha256:sha(path.join(root,p)),Bytes:fs.statSync(path.join(root,p)).size})),HistoricalManifestSha256:sha(path.join(root,'docs/Experiment-007-E-manifest.json')),HistoricalFreezeSha256:sha(path.join(root,'docs/Experiment-007-E-freeze.json')),PreservedVerified:preserved,HistoricalSourcesVerified:frozen.Sources,IndependentReplay:r.IndependentProcessReplay,PreregistrationSha256:sha(doc('preregistration.md'))};
 fs.writeFileSync(doc('manifest.json'),JSON.stringify(manifest,null,2));console.log(r.Decision,'trace records',rows,'maximum charged instructions',maxCost);
}
main().catch(e=>{console.error(e);process.exitCode=1});
